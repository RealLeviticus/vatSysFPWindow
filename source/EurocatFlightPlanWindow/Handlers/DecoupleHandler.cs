using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class DecoupleHandler(IMessenger messenger) : IRequestHandler<DecoupleRequest>
{
    public Task Handle(DecoupleRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (fdr.CoupledTrack is null)
            return Task.CompletedTask;

        RDP.DeCouple(fdr.CoupledTrack);
        fdr.InhibitAutoCouple = true;

        // The other windows that show the flight plan are then NOT CURRENT. This window shows the new data.
        messenger.Send(new FlightPlanUpdatedMessage(fdr));
        if (FDP2.GetFDRs.Contains(fdr))
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));

        return Task.CompletedTask;
    }
}
