using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Messages;
using Microsoft.Extensions.Logging;
using vatsys;
using VatSysExtensions.Core;

namespace EurocatFlightPlanWindow.VatSys;

/// <summary>
/// Sends the vatSys events that the Flight Plan Windows use as messages. Then the view models do not subscribe to the
/// static vatSys events, and the extension can remove all the subscriptions when it stops.
/// </summary>
/// <remarks>
/// vatSys raises the events on its own threads, thus the recipients receive the messages on any thread.
/// </remarks>
public sealed class VatSysEventBridge(IMessenger messenger, ILogger<VatSysEventBridge> logger)
{
    /// <summary>
    /// Subscribes to the vatSys events. The extension host removes the <see cref="IVatSysEvents"/> callback when the
    /// extension stops. Call <see cref="Stop"/> to remove the other subscriptions.
    /// </summary>
    public void Start(IVatSysEvents vatSysEvents)
    {
        vatSysEvents.SubscribeToFdrUpdates(OnFdrUpdated);
        FDP2.FDRsChanged += OnFdrsChanged;
        Network.ValidATCChanged += OnValidAtcChanged;
        MMI.SelectedTrackChanged += OnSelectedTrackChanged;
    }

    public void Stop()
    {
        FDP2.FDRsChanged -= OnFdrsChanged;
        Network.ValidATCChanged -= OnValidAtcChanged;
        MMI.SelectedTrackChanged -= OnSelectedTrackChanged;
    }

    void OnFdrUpdated(FDP2.FDR fdr) => Send(new FlightPlanUpdatedMessage(fdr));

    // vatSys raises this event when it adds or removes a flight plan
    void OnFdrsChanged(object sender, FDP2.FDRsChangedEventArgs e)
    {
        if (e.Change is { } fdr && !FDP2.GetFDRs.Contains(fdr))
            Send(new FlightPlanDeletedMessage(fdr));
    }

    void OnValidAtcChanged(object sender, EventArgs e) => Send(new NetworkConnectionChangedMessage());

    void OnSelectedTrackChanged(object sender, EventArgs e) => Send(new SelectedTrackChangedMessage());

    // An exception that is not caught on a vatSys thread can stop vatSys
    void Send<TMessage>(TMessage message) where TMessage : class
    {
        try
        {
            messenger.Send(message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Cannot send {Message}", typeof(TMessage).Name);
        }
    }
}
