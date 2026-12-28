namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// CNL: Deactivates or finishes the flight plan, after the controller confirms it.
/// </summary>
public record CancelFlightPlanRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
