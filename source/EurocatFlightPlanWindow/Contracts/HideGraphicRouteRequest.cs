using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// Hides the graphic route that <see cref="ShowGraphicRouteRequest"/> showed. If the track is not available any more,
/// the request does nothing.
/// </summary>
/// <remarks>Send the request on the UI thread.</remarks>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record HideGraphicRouteRequest(string Callsign) : IRequest;
