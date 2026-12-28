using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// CRE: Checks that the controller can start to create a flight plan. The callsign can be empty: the controller types it
/// while creating. The response is <c>true</c> if the window
/// can start to create the flight plan.
/// </summary>
/// <remarks>Send the request on the UI thread.</remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign that the controller typed.</param>
/// <param name="ShownCallsign">The callsign of the flight plan that the window shows, or <c>null</c>.</param>
public record BeginCreateFlightPlanRequest(Guid WindowId, string Callsign, string? ShownCallsign)
    : IRequest<bool>, IFlightPlanWindowRequest;
