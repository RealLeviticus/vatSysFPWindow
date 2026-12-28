using vatsys;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// Finds the flight plans that the requests name by their callsign.
/// </summary>
public static class FlightPlanLookup
{
    /// <summary>
    /// The flight plan of the callsign, or <c>null</c>.
    /// </summary>
    public static FDP2.FDR? Find(string? callsign)
    {
        var normalised = FlightPlanText.NormaliseCallsign(callsign);
        return normalised == "" ? null : FDP2.GetFDRs.FirstOrDefault(f => f.Callsign == normalised);
    }

    /// <summary>
    /// The flight plan of the callsign.
    /// </summary>
    /// <exception cref="FlightPlanFunctionException">The callsign has no flight plan.</exception>
    public static FDP2.FDR Get(string? callsign)
    {
        return Find(callsign) ?? throw NoFlightPlan(callsign);
    }

    public static FlightPlanFunctionException NoFlightPlan(string? callsign) =>
        new($"'{FlightPlanText.NormaliseCallsign(callsign)}' : no FDR exists");
}
