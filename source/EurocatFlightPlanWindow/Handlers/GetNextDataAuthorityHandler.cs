using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class GetNextDataAuthorityHandler(IPluginMessenger pluginMessenger)
    : IRequestHandler<GetNextDataAuthorityRequest, string?>
{
    public async Task<string?> Handle(GetNextDataAuthorityRequest request, CancellationToken cancellationToken)
    {
        var callsign = FlightPlanLookup.Get(request.Callsign).Callsign;

        // See CpdlcPluginMessages.GetNextDataAuthority
        var reply = await PluginRequests.Request<GetNextDataAuthorityPayload, NextDataAuthorityReply>(
            pluginMessenger,
            "CPDLC",
            CpdlcPluginMessages.Mailbox,
            CpdlcPluginMessages.GetNextDataAuthority,
            new GetNextDataAuthorityPayload(callsign),
            cancellationToken);

        return reply.NextDataAuthority ?? "";
    }
}
