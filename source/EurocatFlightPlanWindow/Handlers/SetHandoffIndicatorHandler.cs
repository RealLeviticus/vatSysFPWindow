using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class SetHandoffIndicatorHandler(IPluginMessenger pluginMessenger, IMessenger messenger)
    : IRequestHandler<SetHandoffIndicatorRequest>
{
    public async Task Handle(SetHandoffIndicatorRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanChangeHandoffIndicator)
            throw FlightPlanFunctionException.NotAvailable("HND/I", fdr.Callsign);

        var isAutomatic = request.Indicator.Trim().ToUpperInvariant() switch
        {
            "A" => true,
            "M" => false,
            _ => throw new FlightPlanFunctionException("'HND/I' : A or M required")
        };

        await PluginRequests.Request<SetAutoHandoffStatePayload, AutoHandoffStateReply>(
            pluginMessenger,
            "Auto Handoff",
            AutoHandoffPluginMessages.Mailbox,
            AutoHandoffPluginMessages.SetAutoHandoffState,
            new SetAutoHandoffStatePayload(fdr.Callsign, isAutomatic),
            cancellationToken);

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
    }
}
