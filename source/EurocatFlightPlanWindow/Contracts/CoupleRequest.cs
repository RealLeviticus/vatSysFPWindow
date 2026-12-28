namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// MCOU: Couples the flight plan to the selected radar track, or gives the couple back to the system.
/// </summary>
public record CoupleRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
