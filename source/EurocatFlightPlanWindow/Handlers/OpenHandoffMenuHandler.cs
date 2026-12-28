using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class OpenHandoffMenuHandler : IRequestHandler<OpenHandoffMenuRequest>
{
    public Task Handle(OpenHandoffMenuRequest request, CancellationToken cancellationToken)
    {
        MMI.OpenHandoffMenu(FlightPlanLookup.Get(request.Callsign));
        return Task.CompletedTask;
    }
}
