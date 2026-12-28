using EurocatFlightPlanWindow.Integrations;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// HOLD: Gets the hold of the aircraft from the Hold plugin, for the HOLD POINT and HOLD EXIT TIME fields.
/// </summary>
/// <remarks>
/// The response is <c>null</c> if the Hold plugin cannot give the hold. Then the window shows the error, and empty
/// fields. See <see cref="HoldPluginMessages.GetHold"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record GetHoldRequest(Guid WindowId, string Callsign) : IRequest<HoldReply?>, IFlightPlanWindowRequest;
