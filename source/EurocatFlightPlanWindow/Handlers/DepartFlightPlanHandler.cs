using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class DepartFlightPlanHandler(IMessenger messenger, TimeProvider timeProvider)
    : IRequestHandler<DepartFlightPlanRequest>
{
    public Task Handle(DepartFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanDepart)
            throw FlightPlanFunctionException.NotAvailable("DEP", fdr.Callsign);

        try
        {
            // An empty ATD departs the flight now. CDEP cancels the departure.
            if (request.ActualDepartureTime.Trim().Length > 0)
                FDP2.DepartFDR(fdr, request.ActualDepartureTime.Trim());
            else
                FDP2.DepartFDR(fdr, timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (Exception)
        {
            throw new FlightPlanFunctionException("Unable to parse ATD");
        }

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}
