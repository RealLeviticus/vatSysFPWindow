using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using MediatR;

namespace EurocatFlightPlanWindow.Handlers;

public class BeginModifyFlightPlanHandler : IRequestHandler<BeginModifyFlightPlanRequest, bool>
{
    public Task<bool> Handle(BeginModifyFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanModify)
            throw FlightPlanFunctionException.NotAvailable("MOD", fdr.Callsign);

        return Task.FromResult(true);
    }
}
