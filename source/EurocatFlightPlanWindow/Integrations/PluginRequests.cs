using EurocatFlightPlanWindow.FlightPlans;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Integrations;

/// <summary>
/// Sends the messages of the flight plan functions to other plugins. A failure is a
/// <see cref="FlightPlanFunctionException"/>, so that the window shows it in its message area. The message is short (for
/// example, "CPDLC Plugin is not available"): the log has the details.
/// </summary>
public static class PluginRequests
{
    /// <summary>
    /// Sends a message to the plugin, and does not wait for it to handle the message.
    /// </summary>
    public static async Task Send<TPayload>(
        IPluginMessenger messenger,
        string pluginName,
        string mailbox,
        string messageType,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        try
        {
            await messenger.SendAsync(mailbox, messageType, ToContent(payload), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new FlightPlanFunctionException($"{pluginName} Plugin is not available", ex);
        }
    }

    /// <summary>
    /// Sends a request to the plugin, and returns the payload of the reply.
    /// </summary>
    public static async Task<byte[]> Request<TPayload>(
        IPluginMessenger messenger,
        string pluginName,
        string mailbox,
        string messageType,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        // A plugin that is not loaded never replies
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(PluginJson.RequestTimeout);

        try
        {
            var reply = await messenger.RequestAsync(mailbox, messageType, ToContent(payload), timeout.Token);
            return reply.Payload ?? [];
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new FlightPlanFunctionException($"{pluginName} Plugin is not responding");
        }
        catch (Exception ex)
        {
            throw new FlightPlanFunctionException($"{pluginName} Plugin is not available", ex);
        }
    }

    /// <summary>
    /// Sends a request to the plugin, and returns the reply.
    /// </summary>
    public static async Task<TReply> Request<TPayload, TReply>(
        IPluginMessenger messenger,
        string pluginName,
        string mailbox,
        string messageType,
        TPayload payload,
        CancellationToken cancellationToken)
    {
        var reply = await Request(messenger, pluginName, mailbox, messageType, payload, cancellationToken);

        try
        {
            return PluginJson.Serializer.Deserialize<TReply>(reply);
        }
        catch (Exception ex)
        {
            throw new FlightPlanFunctionException($"{pluginName} Plugin sent an invalid reply", ex);
        }
    }

    static MessageContent ToContent<TPayload>(TPayload payload) =>
        new(PluginJson.Serializer.ContentType, PluginJson.Serializer.Serialize(payload));
}
