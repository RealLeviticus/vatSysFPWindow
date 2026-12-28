using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class CoupleHandler(IMessenger messenger) : IRequestHandler<CoupleRequest>
{
    public Task Handle(CoupleRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (fdr.CoupledTrack is not null)
            return Task.CompletedTask;

        var selected = MMI.SelectedTrack;
        if (FlightPlanFunctionAvailability.IsFreeRadarTrack(selected))
        {
            RDP.Couple(fdr, selected.GetRadarTrack());
            fdr.InhibitAutoCouple = true;
            MMI.DeselectTrack();
        }
        else if (fdr.InhibitAutoCouple)
        {
            // Give the couple back to the system
            fdr.InhibitAutoCouple = false;
        }
        else
        {
            throw new FlightPlanFunctionException("Invalid / no radar track selected");
        }

        // The other windows that show the flight plan are then NOT CURRENT. This window shows the new data.
        messenger.Send(new FlightPlanUpdatedMessage(fdr));
        if (FDP2.GetFDRs.Contains(fdr))
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));

        return Task.CompletedTask;
    }
}
