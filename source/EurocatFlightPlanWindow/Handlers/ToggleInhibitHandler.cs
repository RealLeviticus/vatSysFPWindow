using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;
using States = vatsys.FDP2.FDR.FDRStates;

namespace EurocatFlightPlanWindow.Handlers;

public class ToggleInhibitHandler(IMessenger messenger) : IRequestHandler<ToggleInhibitRequest>
{
    public Task Handle(ToggleInhibitRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);

        if (fdr.State == States.STATE_INHIBITED)
            MMI.UnInhibit(fdr);
        else
            MMI.Inhibit(fdr);

        // The other windows that show the flight plan are then NOT CURRENT. This window shows the new data.
        messenger.Send(new FlightPlanUpdatedMessage(fdr));
        if (FDP2.GetFDRs.Contains(fdr))
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));

        return Task.CompletedTask;
    }
}
