using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using MediatR;
using Microsoft.Extensions.Logging;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class HideGraphicRouteHandler(ILogger<HideGraphicRouteHandler> logger) : IRequestHandler<HideGraphicRouteRequest>
{
    public Task Handle(HideGraphicRouteRequest request, CancellationToken cancellationToken)
    {
        // The flight plan or the track can go before the route is hidden
        if (FlightPlanLookup.Find(request.Callsign) is not { } fdr || MMI.FindTrack(fdr) is not { } track)
            return Task.CompletedTask;

        try
        {
            MMI.HideGraphicRoute(track);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cannot hide the graphic route of {Callsign}", request.Callsign);
        }

        return Task.CompletedTask;
    }
}
