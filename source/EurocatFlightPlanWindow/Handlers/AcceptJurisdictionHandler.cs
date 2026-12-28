using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class AcceptJurisdictionHandler(IMessenger messenger) : IRequestHandler<AcceptJurisdictionRequest>
{
    public Task Handle(AcceptJurisdictionRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        MMI.AcceptJurisdiction(fdr);

        // The window shows the new data, and is not NOT CURRENT because of its own change
        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}
