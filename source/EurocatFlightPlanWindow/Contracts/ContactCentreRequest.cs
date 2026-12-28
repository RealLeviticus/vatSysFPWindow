using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after CMC: Changes the next data authority, and instructs the aircraft to log on (CM logon) to a centre, with
/// the CPDLC plugin. A <c>null</c> value does not change.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. See
/// <see cref="Integrations.CpdlcPluginMessages"/>.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="LogonCentre">The centre that the controller typed in CM CONT, or <c>null</c>.</param>
/// <param name="NextDataAuthority">
/// The next data authority that the controller typed in NDA (empty to clear the change), or <c>null</c>.
/// </param>
public record ContactCentreRequest(Guid WindowId, string Callsign, string? LogonCentre, string? NextDataAuthority)
    : IRequest, IFlightPlanWindowRequest;
