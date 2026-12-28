using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class CancelDepartureHandler(IMessenger messenger) : IRequestHandler<CancelDepartureRequest>
{
    public Task Handle(CancelDepartureRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanCancelDeparture)
            throw FlightPlanFunctionException.NotAvailable("CDEP", fdr.Callsign);

        FDP2.CancelFDRDeparture(fdr);

        // The other windows that show the flight plan are then NOT CURRENT. This window shows the new data.
        messenger.Send(new FlightPlanUpdatedMessage(fdr));
        if (FDP2.GetFDRs.Contains(fdr))
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));

        return Task.CompletedTask;
    }
}
