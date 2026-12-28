namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// HND: Opens the vatSys handoff menu of the flight plan.
/// </summary>
public record OpenHandoffMenuRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
