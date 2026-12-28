using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;

namespace EurocatFlightPlanWindow.Handlers;

public class UpdateTerminalDataHandler(IMessenger messenger) : IRequestHandler<UpdateTerminalDataRequest>
{
    public Task Handle(UpdateTerminalDataRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanChangeTerminalData)
            throw FlightPlanFunctionException.NotAvailable("TMA", fdr.Callsign);

        TerminalData.Prepare(fdr, request.TerminalData)();

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}
