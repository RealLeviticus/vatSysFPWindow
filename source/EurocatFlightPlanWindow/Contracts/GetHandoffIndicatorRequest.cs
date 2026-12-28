using EurocatFlightPlanWindow.Integrations;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// HND/I: Gets the handoff indicator of the flight plan from the Auto Handoff extension, for the HND/I field.
/// <c>true</c> is automatic (A), and <c>false</c> is manual (M).
/// </summary>
/// <remarks>
/// The response is <c>null</c> if the Auto Handoff extension cannot give the indicator. Then the window shows the
/// error, and an empty field. See <see cref="AutoHandoffPluginMessages.GetAutoHandoffState"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record GetHandoffIndicatorRequest(Guid WindowId, string Callsign) : IRequest<bool?>, IFlightPlanWindowRequest;
