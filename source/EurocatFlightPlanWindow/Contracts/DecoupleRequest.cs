namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// DCOU: Breaks the radar couple of the flight plan, and stops the automatic couple.
/// </summary>
public record DecoupleRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
