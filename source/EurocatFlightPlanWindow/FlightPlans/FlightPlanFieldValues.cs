using vatsys;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// The text of each field of the Flight Plan Window. The property names are the labels of the fields in the window.
/// </summary>
/// <remarks>
/// The window gets the values of a flight plan from <see cref="FromFdr"/>, and gives the values that the controller
/// typed to the handlers that create and modify flight plans.
/// </remarks>
public sealed record FlightPlanFieldValues
{
    public static FlightPlanFieldValues Empty { get; } = new();

    // System data
    public string Fpl { get; init; } = "";
    public string Csec { get; init; } = "";
    public string Pssr { get; init; } = "";
    public string Assr { get; init; } = "";
    public string Opdata { get; init; } = "";
    public string Atd { get; init; } = "";

    // Flight data
    public string Acid { get; init; } = "";
    public string Frul { get; init; } = "";
    public string Typ1 { get; init; } = "";
    public string Typ2 { get; init; } = "";
    public string Typ3 { get; init; } = "";
    public string Adep { get; init; } = "";
    public string Etd { get; init; } = "";
    public string Ades { get; init; } = "";
    public string Rfl { get; init; } = "";

    // Route and remarks
    public string Rte { get; init; } = "";
    public string Other { get; init; } = "";

    // Equipment
    public string Ftyp { get; init; } = "S";
    public string Equip1 { get; init; } = "";
    public string Equip2 { get; init; } = "";
    public string Tas { get; init; } = "";
    public string Eet { get; init; } = "";
    public string Altn1 { get; init; } = "";
    public string Altn2 { get; init; } = "";
    public string Regn { get; init; } = "";

    /// <summary>
    /// The values that the window shows for the flight plan.
    /// </summary>
    public static FlightPlanFieldValues FromFdr(FDP2.FDR fdr)
    {
        var sector = fdr.ControllingSector?.Name ?? "";

        return new FlightPlanFieldValues
        {
            Fpl = FlightPlanFunctionAvailability.GetStateText(fdr.State),
            Csec = sector.Length > 3 ? sector.Substring(0, 3) + "*" : sector,
            Pssr = GetTransponderCode(fdr),
            Assr = fdr.AssignedSSRCode != -1 && SquawkAssignment.IsCodeDiscrete(fdr.AssignedSSRCode)
                ? FormatSsrCode(fdr.AssignedSSRCode)
                : "",
            Opdata = fdr.LabelOpData ?? "",
            Atd = fdr.ATD != DateTime.MaxValue ? fdr.ATD.ToString("HHmm") : "",

            Acid = fdr.Callsign ?? "",
            Frul = fdr.FlightRules ?? "",
            Typ1 = fdr.AircraftCount.ToString(),
            Typ2 = fdr.AircraftType ?? "",
            Typ3 = fdr.AircraftWake ?? "",
            Adep = fdr.DepAirport ?? "",
            Etd = fdr.ETD.ToString("HHmm"),
            Ades = fdr.DesAirport ?? "",
            Rfl = (fdr.RFL / 100).ToString("D3"),

            Rte = fdr.Route ?? "",
            Other = fdr.Remarks ?? "",

            // The flight type is always S (scheduled): vatSys has no flight type
            Ftyp = "S",
            Equip1 = fdr.AircraftEquip ?? "",
            Equip2 = fdr.AircraftSurvEquip ?? "",
            Tas = fdr.TAS.ToString(),
            Eet = fdr.EET.ToString("hhmm"),
            Altn1 = fdr.AltAirport ?? "",
            Altn2 = "",
            Regn = FlightPlanText.ParseRegistration(fdr.Remarks)
        };
    }

    static string GetTransponderCode(FDP2.FDR fdr)
    {
        try
        {
            var pilot = fdr.CoupledTrack?.ActualAircraft;
            return pilot is null ? "" : FormatSsrCode(pilot.TransponderCode);
        }
        catch (Exception)
        {
            // The coupled track can go while this reads it
            return "";
        }
    }

    // Mode A codes have the prefix A, for example A3412
    static string FormatSsrCode(int code) => SystemData.FormatSsrCode(code);
}
