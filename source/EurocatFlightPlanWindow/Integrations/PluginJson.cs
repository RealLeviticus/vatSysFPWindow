using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Integrations;

/// <summary>
/// The serializer of the messages to and from other plugins.
/// </summary>
public static class PluginJson
{
    public static JsonMessageSerializer Serializer { get; } = new();

    /// <summary>
    /// How long a request to another plugin can take. A plugin that is not loaded never replies.
    /// </summary>
    public static TimeSpan RequestTimeout { get; } = TimeSpan.FromSeconds(3);
}
