namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ACC: Accepts the jurisdiction of the flight plan.
/// </summary>
public record AcceptJurisdictionRequest(Guid WindowId, string Callsign) : FlightPlanFunctionRequest(WindowId, Callsign);
