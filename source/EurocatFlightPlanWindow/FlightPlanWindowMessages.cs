namespace EurocatFlightPlanWindow;

/// <summary>
/// The plugin messages that other plugins (for example, the buttons of the Eurocat Menus plugin) use to select the
/// Flight Plan Window. Send these messages to the mailbox <see cref="Extension.MailboxName"/>.
/// </summary>
/// <remarks>
/// The message types are a public contract. Other plugins depend on them, so do not change them.
/// </remarks>
public static class FlightPlanWindowMessages
{
    /// <summary>
    /// Selects the other Flight Plan Window: the window of this extension, or the vatSys window. The message has no
    /// content.
    /// </summary>
    public const string Toggle = $"{Extension.MailboxName}.toggle";

    /// <summary>
    /// The extension broadcasts this message when it starts, and when the Flight Plan Window of this extension is
    /// selected.
    /// </summary>
    public const string Enabled = $"{Extension.MailboxName}.enabled";

    /// <summary>
    /// The extension broadcasts this message when it starts, and when the vatSys Flight Plan Window is selected.
    /// </summary>
    public const string Disabled = $"{Extension.MailboxName}.disabled";
}
