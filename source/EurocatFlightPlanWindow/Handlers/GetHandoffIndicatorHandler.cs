using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class GetHandoffIndicatorHandler(IPluginMessenger pluginMessenger)
    : IRequestHandler<GetHandoffIndicatorRequest, bool?>
{
    public async Task<bool?> Handle(GetHandoffIndicatorRequest request, CancellationToken cancellationToken)
    {
        var callsign = FlightPlanLookup.Get(request.Callsign).Callsign;

        var reply = await PluginRequests.Request<GetAutoHandoffStatePayload, AutoHandoffStateReply>(
            pluginMessenger,
            "Auto Handoff",
            AutoHandoffPluginMessages.Mailbox,
            AutoHandoffPluginMessages.GetAutoHandoffState,
            new GetAutoHandoffStatePayload(callsign),
            cancellationToken);

        return reply.IsEnabled;
    }
}
