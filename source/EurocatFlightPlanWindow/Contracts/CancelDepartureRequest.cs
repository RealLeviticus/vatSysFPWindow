namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// CDEP: Cancels the departure of the flight plan.
/// </summary>
public record CancelDepartureRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
