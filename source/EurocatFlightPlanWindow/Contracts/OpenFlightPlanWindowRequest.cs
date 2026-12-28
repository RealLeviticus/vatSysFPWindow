using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// Opens a new Flight Plan Window. More than one window can be open, the same as the vatSys window.
/// </summary>
/// <remarks>
/// Send the request on the UI thread. The window is open when the request completes.
/// </remarks>
/// <param name="Callsign">The callsign of the flight plan to show, or <c>null</c> for an empty window.</param>
public record OpenFlightPlanWindowRequest(string? Callsign) : IRequest;
