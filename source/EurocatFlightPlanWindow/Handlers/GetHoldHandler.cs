using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class GetHoldHandler(IPluginMessenger pluginMessenger) : IRequestHandler<GetHoldRequest, HoldReply?>
{
    public async Task<HoldReply?> Handle(GetHoldRequest request, CancellationToken cancellationToken)
    {
        var callsign = FlightPlanLookup.Get(request.Callsign).Callsign;

        // The Hold plugin handles this request from its branch feat/get-hold-message. See HoldPluginMessages.GetHold.
        return await PluginRequests.Request<GetHoldPayload, HoldReply>(
            pluginMessenger,
            "Hold",
            HoldPluginMessages.Mailbox,
            HoldPluginMessages.GetHold,
            new GetHoldPayload(callsign),
            cancellationToken);
    }
}
