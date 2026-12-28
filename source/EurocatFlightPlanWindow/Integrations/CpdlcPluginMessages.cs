namespace EurocatFlightPlanWindow.Integrations;

/// <summary>
/// The messages that the CMC function sends to the CPDLC plugin (https://github.com/YuKitsune/CPDLCPlugin).
/// </summary>
/// <remarks>
/// The CPDLC plugin handles these requests from its branch feat/get-next-data-authority-message. The messenger does not
/// send the exceptions of the CPDLC plugin back, thus the replies of the requests that change something have an
/// <c>Error</c>.
/// </remarks>
public static class CpdlcPluginMessages
{
    /// <summary>
    /// The mailbox of the CPDLC plugin.
    /// </summary>
    public const string Mailbox = "dev.eoinmotherway.cpdlc";

    /// <summary>
    /// A request for the next data authority of an aircraft. The payload is <see cref="GetNextDataAuthorityPayload"/>,
    /// and the reply is <see cref="NextDataAuthorityReply"/>.
    /// </summary>
    public const string GetNextDataAuthority = "dev.eoinmotherway.cpdlc.get-next-data-authority";

    /// <summary>
    /// Changes the next data authority of an aircraft by hand (for simulation). The payload is
    /// <see cref="ChangeNextDataAuthorityPayload"/>, and the reply is <see cref="ChangeNextDataAuthorityReply"/>. An
    /// empty next data authority clears the change, and the CPDLC plugin calculates it again.
    /// </summary>
    public const string ChangeNextDataAuthority = "dev.eoinmotherway.cpdlc.change-next-data-authority";

    /// <summary>
    /// Instructs an aircraft to log on (CM logon) to a centre. The payload is <see cref="InstructLogonPayload"/>, and
    /// the reply is <see cref="InstructLogonReply"/>.
    /// </summary>
    public const string InstructLogon = "dev.eoinmotherway.cpdlc.instruct-logon";
}

/// <param name="Callsign">The callsign of the aircraft.</param>
public sealed record GetNextDataAuthorityPayload(string Callsign);

/// <summary>
/// The reply to <see cref="CpdlcPluginMessages.GetNextDataAuthority"/>.
/// </summary>
/// <param name="NextDataAuthority">The next data authority, or <c>null</c> if there is none.</param>
public sealed record NextDataAuthorityReply(string? NextDataAuthority);

/// <param name="Callsign">The callsign of the aircraft.</param>
/// <param name="NextDataAuthority">The ATSU code of the next data authority, or empty to clear the change.</param>
public sealed record ChangeNextDataAuthorityPayload(string Callsign, string NextDataAuthority);

/// <summary>
/// The reply to <see cref="CpdlcPluginMessages.ChangeNextDataAuthority"/>.
/// </summary>
/// <param name="NextDataAuthority">The new next data authority, or <c>null</c>.</param>
/// <param name="Error"><c>null</c>, or the reason that the CPDLC plugin did not change it.</param>
public sealed record ChangeNextDataAuthorityReply(string? NextDataAuthority, string? Error);

/// <param name="Callsign">The callsign of the aircraft.</param>
/// <param name="StationId">The centre that the aircraft must log on to, as the controller typed it in CM CONT.</param>
public sealed record InstructLogonPayload(string Callsign, string StationId);

/// <summary>
/// The reply to <see cref="CpdlcPluginMessages.InstructLogon"/>.
/// </summary>
/// <param name="Error"><c>null</c>, or the reason that the CPDLC plugin did not send the instruction.</param>
public sealed record InstructLogonReply(string? Error);
