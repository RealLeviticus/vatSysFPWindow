using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// CMC: Gets the next data authority (NDA) of the aircraft from the CPDLC plugin.
/// </summary>
/// <remarks>
/// The response is an empty string if the aircraft has no next data authority, and <c>null</c> if the CPDLC plugin
/// cannot give it. See <see cref="Integrations.CpdlcPluginMessages.GetNextDataAuthority"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public record GetNextDataAuthorityRequest(Guid WindowId, string Callsign) : IRequest<string?>, IFlightPlanWindowRequest;
