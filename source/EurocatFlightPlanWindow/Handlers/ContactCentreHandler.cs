using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class ContactCentreHandler(IPluginMessenger pluginMessenger, IMessenger messenger)
    : IRequestHandler<ContactCentreRequest>
{
    public async Task Handle(ContactCentreRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanContactCentre)
            throw FlightPlanFunctionException.NotAvailable("CMC", fdr.Callsign);

        var logonCentre = request.LogonCentre?.Trim().ToUpperInvariant();
        var nextDataAuthority = request.NextDataAuthority?.Trim().ToUpperInvariant();

        // Change the next data authority first, so that the aircraft logs on with the new one
        if (nextDataAuthority is not null)
        {
            var reply = await PluginRequests.Request<ChangeNextDataAuthorityPayload, ChangeNextDataAuthorityReply>(
                pluginMessenger,
                "CPDLC",
                CpdlcPluginMessages.Mailbox,
                CpdlcPluginMessages.ChangeNextDataAuthority,
                new ChangeNextDataAuthorityPayload(fdr.Callsign, nextDataAuthority),
                cancellationToken);

            if (reply.Error is { } error)
                throw new FlightPlanFunctionException($"'NDA' : {error}");
        }

        if (!string.IsNullOrEmpty(logonCentre))
        {
            var reply = await PluginRequests.Request<InstructLogonPayload, InstructLogonReply>(
                pluginMessenger,
                "CPDLC",
                CpdlcPluginMessages.Mailbox,
                CpdlcPluginMessages.InstructLogon,
                new InstructLogonPayload(fdr.Callsign, logonCentre!),
                cancellationToken);

            if (reply.Error is { } error)
                throw new FlightPlanFunctionException($"'CM CONT' : {error}");
        }

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
    }
}
