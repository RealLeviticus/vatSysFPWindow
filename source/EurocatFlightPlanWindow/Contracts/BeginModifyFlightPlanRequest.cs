using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// MOD: Checks that the controller can modify the flight plan. The response is <c>true</c> if the window can start to
/// modify the flight plan.
/// </summary>
/// <remarks>Send the request on the UI thread.</remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record BeginModifyFlightPlanRequest(Guid WindowId, string Callsign) : IRequest<bool>, IFlightPlanWindowRequest;
