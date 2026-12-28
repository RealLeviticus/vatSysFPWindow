using EurocatFlightPlanWindow.Integrations;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after HND/I: Sets the handoff indicator of the flight plan with the Auto Handoff extension. A is automatic
/// handoff, and M is manual.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. See
/// <see cref="AutoHandoffPluginMessages.SetAutoHandoffState"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="Indicator">The text of the HND/I field.</param>
public record SetHandoffIndicatorRequest(Guid WindowId, string Callsign, string Indicator)
    : IRequest, IFlightPlanWindowRequest;
