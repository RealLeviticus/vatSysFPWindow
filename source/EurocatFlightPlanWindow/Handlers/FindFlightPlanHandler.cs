using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EurocatFlightPlanWindow.Handlers;

public class FindFlightPlanHandler(IMessenger messenger, TimeProvider timeProvider, ILogger<FindFlightPlanHandler> logger)
    : IRequestHandler<FindFlightPlanRequest>
{
    // The time to wait for the network to send a flight plan
    static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(3);

    public async Task Handle(FindFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var callsign = FlightPlanText.NormaliseCallsign(request.Callsign);
        if (callsign == "")
            return;

        if (FlightPlanLookup.Find(callsign) is { } localFdr)
        {
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, localFdr));
            return;
        }

        // There is no local flight plan. Clear the window, and ask the network for the plan, the same as the vatSys
        // window.
        messenger.Send(new ShowFlightPlanMessage(request.WindowId, null));

        var networkHasNoFlightPlan = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Action? unsubscribe = null;
        try
        {
            unsubscribe = FlightPlanInternals.SubscribeNoFlightPlan(noFlightPlanCallsign =>
            {
                if (FlightPlanText.NormaliseCallsign(noFlightPlanCallsign) == callsign)
                    networkHasNoFlightPlan.TrySetResult(true);
            });
        }
        catch (Exception ex)
        {
            // Without the event, the timeout still finds that the flight plan did not come
            logger.LogWarning(ex, "Cannot find when the network has no flight plan");
        }

        try
        {
            FlightPlanInternals.SendFlightPlanRequest(callsign);

            var timeout = timeProvider.Delay(RequestTimeout, cancellationToken);
            var completed = await Task.WhenAny(networkHasNoFlightPlan.Task, timeout);
            cancellationToken.ThrowIfCancellationRequested();

            // The await continues on the UI thread, so the handler can read the flight plans and send the message
            var fdr = completed == networkHasNoFlightPlan.Task ? null : FlightPlanLookup.Find(callsign);
            if (fdr is null)
                throw FlightPlanLookup.NoFlightPlan(callsign);

            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        }
        finally
        {
            unsubscribe?.Invoke();
        }
    }
}
