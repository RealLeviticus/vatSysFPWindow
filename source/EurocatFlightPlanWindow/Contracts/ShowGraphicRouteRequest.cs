using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// RTE: Shows the graphic route of the track of the flight plan. The response is <c>true</c> if the route shows.
/// </summary>
/// <remarks>Send the request on the UI thread.</remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record ShowGraphicRouteRequest(Guid WindowId, string Callsign) : IRequest<bool>, IFlightPlanWindowRequest;
