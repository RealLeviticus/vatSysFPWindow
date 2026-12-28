using EurocatFlightPlanWindow.FlightPlans;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after TMA: Sets the departure and arrival data: the runways, the SID, and the STAR.
/// </summary>
/// <remarks>
/// The handler checks all the values before it changes the flight plan. Then it sends
/// <see cref="Messages.ShowFlightPlanMessage"/> to the window. Send the request on the UI thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="TerminalData">The new runways, SID, and STAR.</param>
public record UpdateTerminalDataRequest(Guid WindowId, string Callsign, TerminalDataValues TerminalData)
    : IRequest, IFlightPlanWindowRequest;
