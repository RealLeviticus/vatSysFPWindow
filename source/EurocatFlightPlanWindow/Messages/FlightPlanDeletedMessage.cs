using vatsys;

namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// vatSys deleted the flight plan. The windows that show it become empty. The recipients can receive this message on
/// any thread.
/// </summary>
public record FlightPlanDeletedMessage(FDP2.FDR Fdr);
