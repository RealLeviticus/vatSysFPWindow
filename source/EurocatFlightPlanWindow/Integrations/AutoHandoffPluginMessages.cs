namespace EurocatFlightPlanWindow.Integrations;

/// <summary>
/// The messages that the HND/I function sends to the Auto Handoff extension
/// (https://github.com/YuKitsune/AutoHandoffExtension).
/// </summary>
/// <remarks>
/// The payloads are JSON (<see cref="PluginJson.Serializer"/>). The property names are the same as the names of the
/// records below, and are case-sensitive.
/// </remarks>
public static class AutoHandoffPluginMessages
{
    /// <summary>
    /// The mailbox of the Auto Handoff extension.
    /// </summary>
    public const string Mailbox = "dev.eoinmotherway.autohandoff";

    /// <summary>
    /// A request for the automatic handoff state of a flight. The payload is <see cref="GetAutoHandoffStatePayload"/>,
    /// and the reply is <see cref="AutoHandoffStateReply"/>.
    /// </summary>
    public const string GetAutoHandoffState = "dev.eoinmotherway.autohandoff.get-auto-handoff-state";

    /// <summary>
    /// Enables or disables automatic handoff for a flight. The payload is <see cref="SetAutoHandoffStatePayload"/>,
    /// and the reply is <see cref="AutoHandoffStateReply"/> with the new state.
    /// </summary>
    public const string SetAutoHandoffState = "dev.eoinmotherway.autohandoff.set-auto-handoff-state";
}

/// <param name="Callsign">The callsign of the aircraft.</param>
public sealed record GetAutoHandoffStatePayload(string Callsign);

/// <param name="Callsign">The callsign of the aircraft.</param>
/// <param name="IsEnabled"><c>true</c> to enable automatic handoff, <c>false</c> to disable it.</param>
public sealed record SetAutoHandoffStatePayload(string Callsign, bool IsEnabled);

/// <param name="Callsign">The callsign of the aircraft.</param>
/// <param name="IsEnabled"><c>true</c> if automatic handoff is enabled for the flight.</param>
public sealed record AutoHandoffStateReply(string Callsign, bool IsEnabled);
