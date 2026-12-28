using vatsys;

namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// The flight plan changed. The windows that show it show the new data.
/// </summary>
/// <remarks>
/// vatSys sends the flight plan updates on its own threads. Thus, the recipients can receive this message on any thread.
/// </remarks>
public record FlightPlanUpdatedMessage(FDP2.FDR Fdr);
