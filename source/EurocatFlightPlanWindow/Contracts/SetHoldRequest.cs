using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after HOLD: Initiates a hold with the Hold plugin, or terminates the hold if HOLD POINT is empty.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. See
/// <see cref="Integrations.HoldPluginMessages"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="HoldPoint">The waypoint of the hold, or an empty string to terminate the hold.</param>
/// <param name="ExitTime">The UTC exit time that the controller typed (HHmm), or an empty string for the default length.</param>
public record SetHoldRequest(Guid WindowId, string Callsign, string HoldPoint, string ExitTime)
    : IRequest, IFlightPlanWindowRequest;
