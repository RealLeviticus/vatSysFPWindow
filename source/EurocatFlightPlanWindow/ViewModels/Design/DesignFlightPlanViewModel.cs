namespace EurocatFlightPlanWindow.ViewModels.Design;

/// <summary>
/// Sample data for the XAML designer: a domestic flight plan, in the TMA function, so that the function fields row
/// shows fields. The view only uses this class in design mode (<c>d:DataContext</c>), and never at run time.
/// </summary>
/// <remarks>
/// The class has the properties that the view binds to, with the same names as <see cref="FlightPlanViewModel"/>. It
/// has no commands, thus the designer shows all the buttons on. It does not use vatSys, which the designer cannot
/// load.
/// </remarks>
public sealed class DesignFlightPlanViewModel
{
    // ---- system row ----
    public FieldViewModel FlightPlanState { get; } = Field("CONT");
    public FieldViewModel ControllingSector { get; } = Field("ARL");
    public FieldViewModel PreviousSsrCode { get; } = Field("A3412");
    public FieldViewModel AssignedSsrCode { get; } = Field("A3412");
    public FieldViewModel OpData { get; } = Field("RV");
    public FieldViewModel ActualTimeOfDeparture { get; } = Field("0412");

    // ---- flight row ----
    public FieldViewModel AircraftId { get; } = Field("QFA401", isEditable: true);
    public FieldViewModel FlightRules { get; } = Field("I");
    public FieldViewModel Typ1 { get; } = Field("1");
    public FieldViewModel Typ2 { get; } = Field("A333");
    public FieldViewModel Typ3 { get; } = Field("H");
    public FieldViewModel DepartureAirport { get; } = Field("YSSY");
    public FieldViewModel EstimatedTimeOfDeparture { get; } = Field("0400");
    public FieldViewModel DestinationAirport { get; } = Field("YMML");
    public FieldViewModel RequestedFlightLevel { get; } = Field("340");

    // ---- route and remarks ----
    public FieldViewModel Route { get; } = Field(
        "DCT WOL H65 RAZZI Q29 LIZZI DCT BOOIN DCT ARBEY DCT MARLN DCT KEPPA DCT LIZZI DCT YMML " +
        "DCT BOOIN DCT ARBEY DCT MARLN DCT KEPPA");
    public FieldViewModel Remarks { get; } = Field("PBN/A1B1C1D1O1S2 DOF/261228 REG/VHQPA RMK/TCAS");

    // ---- equipment row ----
    public FieldViewModel FlightType { get; } = Field("S");
    public FieldViewModel Equip1 { get; } = Field("SDE2E3FGHIJ1J3J4J5M1RWXY");
    public FieldViewModel Equip2 { get; } = Field("LB1D1");
    public FieldViewModel TrueAirspeed { get; } = Field("480");
    public FieldViewModel EstimatedElapsedTime { get; } = Field("0110");
    public FieldViewModel Alternate { get; } = Field("YMAV");
    public FieldViewModel Alternate2 { get; } = Field("");
    public FieldViewModel Registration { get; } = Field("VHQPA");

    // ---- function fields (TMA) ----
    public FieldViewModel ArrivalRunway { get; } = Field("16", isEditable: true);
    public FieldViewModel DepartureRunway { get; } = Field("34L", isEditable: true);
    public FieldViewModel Sid { get; } = Field("WOL6", isEditable: true);
    public FieldViewModel Star { get; } = Field("BOOIN4A", isEditable: true);

    public IReadOnlyList<FunctionFieldSlot> FunctionFieldSlots => FunctionFieldSlot.Row(
        new FunctionFieldSlot("ARWY", ArrivalRunway, 3),
        new FunctionFieldSlot("DRWY", DepartureRunway, 3),
        new FunctionFieldSlot("SID", Sid, 7),
        new FunctionFieldSlot("STAR", Star, 7));

    // ---- labels ----
    public string Stage => "1/1";
    public string UpdateTime => "04:12:36";
    public FlightPlanWindowMode ActiveMode => FlightPlanWindowMode.TerminalData;
    public bool IsNotCurrent => true;

    // Set HasError to true to see the message area with the warning colour
    public string ErrorMessage => "'QFA401' : sample message";
    public bool HasError => false;

    static FieldViewModel Field(string text, bool isEditable = false)
    {
        var field = new FieldViewModel { IsEditable = isEditable };
        field.Set(text);
        return field;
    }
}
