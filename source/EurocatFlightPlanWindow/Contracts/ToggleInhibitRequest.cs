namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// INHI: Inhibits the flight plan, or removes the inhibit.
/// </summary>
public record ToggleInhibitRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
