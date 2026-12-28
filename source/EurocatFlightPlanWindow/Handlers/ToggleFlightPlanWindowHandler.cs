using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.Settings;
using MediatR;
using Microsoft.Extensions.Logging;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class ToggleFlightPlanWindowHandler(
    FlightPlanWindowSelection selection,
    IMessenger messenger,
    IPluginMessenger pluginMessenger,
    ILogger<ToggleFlightPlanWindowHandler> logger)
    : IRequestHandler<ToggleFlightPlanWindowRequest, bool>
{
    public Task<bool> Handle(ToggleFlightPlanWindowRequest request, CancellationToken cancellationToken)
    {
        var isEnabled = selection.Toggle();

        // The settings menu item shows the selection
        messenger.Send(new FlightPlanWindowSelectionChangedMessage(isEnabled));

        // The other plugins (for example, a toggle button of the Eurocat Menus plugin) show the selection
        try
        {
            pluginMessenger.Broadcast(isEnabled ? FlightPlanWindowMessages.Enabled : FlightPlanWindowMessages.Disabled);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cannot send the selection of the Flight Plan Window to the other plugins");
        }

        return Task.FromResult(isEnabled);
    }
}
