using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER on a callsign: Shows the flight plan of the callsign in the window. If there is no flight plan for the
/// callsign, the handler asks the network for it, and waits for the reply.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window when it finds the flight plan. Send the
/// request on the UI thread. Cancel it to stop waiting for the network.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign that the controller typed.</param>
public record FindFlightPlanRequest(Guid WindowId, string Callsign) : IRequest, IFlightPlanWindowRequest;
