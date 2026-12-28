namespace EurocatFlightPlanWindow.Integrations;

/// <summary>
/// The messages that the HOLD function sends to the Hold plugin (https://github.com/YuKitsune/HoldPlugin).
/// </summary>
/// <remarks>
/// The payloads are JSON (<see cref="PluginJson.Serializer"/>). The property names are the same as the names of the
/// records below.
/// </remarks>
public static class HoldPluginMessages
{
    /// <summary>
    /// The mailbox of the Hold plugin.
    /// </summary>
    public const string Mailbox = "dev.eoinmotherway.hold";

    /// <summary>
    /// Initiates a hold. The payload is <see cref="InitiateHoldPayload"/>. The Hold plugin handles this message.
    /// </summary>
    public const string InitiateHold = "dev.eoinmotherway.hold.initiate-hold";

    /// <summary>
    /// Terminates the hold of an aircraft. The payload is <see cref="TerminateHoldPayload"/>. The Hold plugin handles
    /// this message.
    /// </summary>
    public const string TerminateHold = "dev.eoinmotherway.hold.terminate-hold";

    /// <summary>
    /// A request for the hold of an aircraft. The payload is <see cref="GetHoldPayload"/>, and the reply is
    /// <see cref="HoldReply"/>.
    /// </summary>
    /// <remarks>
    /// The Hold plugin handles this request from its branch feat/get-hold-message. Until that is released, the HOLD
    /// function shows empty fields and a message, and can still initiate and terminate holds.
    /// </remarks>
    public const string GetHold = "dev.eoinmotherway.hold.get-hold";
}

/// <param name="Callsign">The callsign of the aircraft.</param>
/// <param name="WaypointName">The name of the waypoint in the flight plan route.</param>
/// <param name="ExitTime">The UTC exit time of the hold, or <c>null</c> for the default length.</param>
public sealed record InitiateHoldPayload(string Callsign, string WaypointName, DateTime? ExitTime);

/// <param name="Callsign">The callsign of the aircraft.</param>
public sealed record TerminateHoldPayload(string Callsign);

/// <param name="Callsign">The callsign of the aircraft.</param>
public sealed record GetHoldPayload(string Callsign);

/// <summary>
/// The reply to <see cref="HoldPluginMessages.GetHold"/>.
/// </summary>
/// <param name="WaypointName">The waypoint of the hold, or <c>null</c> if the aircraft does not hold.</param>
/// <param name="ExitTime">The UTC exit time of the hold, or <c>null</c>.</param>
public sealed record HoldReply(string? WaypointName, DateTime? ExitTime);
