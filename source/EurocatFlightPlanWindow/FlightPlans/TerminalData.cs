using vatsys;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// The departure and arrival data of a flight plan (the runways, the SID, and the STAR), as the TMA function
/// changes it.
/// </summary>
/// <param name="ArrivalRunway">The new arrival runway (ARWY), or <c>null</c> to keep it.</param>
/// <param name="DepartureRunway">The new departure runway (DRWY), or <c>null</c> to keep it.</param>
/// <param name="Sid">The new SID, or <c>null</c> to keep it.</param>
/// <param name="Star">The new STAR, or <c>null</c> to keep it.</param>
public sealed record TerminalDataValues(string? ArrivalRunway, string? DepartureRunway, string? Sid, string? Star)
{
    public static TerminalDataValues Unchanged { get; } = new(null, null, null, null);
}

public static class TerminalData
{
    /// <summary>
    /// The arrival runway, the departure runway, the SID, and the STAR of the flight plan, as the window shows them.
    /// </summary>
    public static (string ArrivalRunway, string DepartureRunway, string Sid, string Star) Read(FDP2.FDR fdr) =>
        (fdr.ArrivalRunway?.Name ?? "", fdr.DepartureRunway?.Name ?? "", fdr.SID?.Name ?? "", fdr.STAR?.Name ?? "");

    /// <summary>
    /// Checks all the values, and returns an action that sets them. If a value is not valid, this method throws, and
    /// nothing changes. Thus, a handler can check the values before it changes other data.
    /// </summary>
    /// <remarks>
    /// An empty value keeps the data: the vatSys functions that set the data do not accept "none".
    /// </remarks>
    /// <exception cref="FlightPlanFunctionException">A value is not valid.</exception>
    public static Action Prepare(FDP2.FDR fdr, TerminalDataValues values)
    {
        var arrivalRunway = Value(values.ArrivalRunway) is { } arwy ? FindRunway(fdr.DesAirport, arwy) : null;
        var departureRunway = Value(values.DepartureRunway) is { } drwy ? FindRunway(fdr.DepAirport, drwy) : null;

        var sid = Value(values.Sid) is { } sidName
            ? FindSid(fdr.DepAirport, departureRunway ?? fdr.DepartureRunway, sidName)
            : null;
        var star = Value(values.Star) is { } starName
            ? FindStar(fdr.DesAirport, arrivalRunway ?? fdr.ArrivalRunway, starName)
            : null;

        return () =>
        {
            // The runways first, because vatSys can change the SID and the STAR when the runway changes
            if (arrivalRunway is not null && arrivalRunway != fdr.ArrivalRunway)
                FDP2.SetArrivalRunway(fdr, arrivalRunway);
            if (departureRunway is not null && departureRunway != fdr.DepartureRunway)
                FDP2.SetDepartureRunway(fdr, departureRunway);
            if (sid is not null && sid != fdr.SID)
                FDP2.SetSID(fdr, sid);
            if (star is not null && star != fdr.STAR)
                FDP2.SetSTAR(fdr, star);
        };
    }

    static string? Value(string? text) => text?.Trim().ToUpperInvariant() is { Length: > 0 } value ? value : null;

    static Airspace2.SystemRunway FindRunway(string? airport, string name)
    {
        return GetRunways(airport).FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new FlightPlanFunctionException($"'{name}' : runway not available for {airport}");
    }

    static Airspace2.SIDSTAR FindSid(string? airport, Airspace2.SystemRunway? runway, string name)
    {
        // A SID of the departure runway, or of any runway of the aerodrome if the flight has no departure runway
        var runways = runway is not null ? [runway] : GetRunways(airport);
        var sids = runways.SelectMany(r => r.SIDs ?? []).Select(key => key.sidStar);

        return FindProcedure(sids, name) ?? throw new FlightPlanFunctionException(
            runway is null ? $"'{name}' : SID not available for {airport}" : $"'{name}' : SID not available for runway {runway.Name}");
    }

    static Airspace2.SIDSTAR FindStar(string? airport, Airspace2.SystemRunway? runway, string name)
    {
        var runways = runway is not null ? [runway] : GetRunways(airport);
        var stars = runways.SelectMany(r => (IEnumerable<Airspace2.SystemRunway.SIDSTARKey>?)r.STARApproaches?.Keys ?? []).Select(key => key.sidStar);

        return FindProcedure(stars, name) ?? throw new FlightPlanFunctionException(
            runway is null ? $"'{name}' : STAR not available for {airport}" : $"'{name}' : STAR not available for runway {runway.Name}");
    }

    static Airspace2.SIDSTAR? FindProcedure(IEnumerable<Airspace2.SIDSTAR?> procedures, string name) =>
        procedures.FirstOrDefault(p => p is not null && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

    static IReadOnlyList<Airspace2.SystemRunway> GetRunways(string? airport)
    {
        if (string.IsNullOrWhiteSpace(airport))
            return [];

        try
        {
            return Airspace2.GetRunways(airport) ?? [];
        }
        catch (Exception)
        {
            return [];
        }
    }
}
