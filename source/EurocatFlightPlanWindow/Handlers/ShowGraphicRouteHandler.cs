using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class ShowGraphicRouteHandler : IRequestHandler<ShowGraphicRouteRequest, bool>
{
    public Task<bool> Handle(ShowGraphicRouteRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        var track = MMI.FindTrack(fdr) ?? throw new FlightPlanFunctionException("No track to display route for");

        MMI.ShowGraphicRoute(track);
        return Task.FromResult(true);
    }
}
