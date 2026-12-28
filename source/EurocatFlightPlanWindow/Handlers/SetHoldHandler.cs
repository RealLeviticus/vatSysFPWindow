using System.Globalization;
using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Integrations;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using VatSysExtensions.Messaging;

namespace EurocatFlightPlanWindow.Handlers;

public class SetHoldHandler(IPluginMessenger pluginMessenger, IMessenger messenger, TimeProvider timeProvider)
    : IRequestHandler<SetHoldRequest>
{
    public async Task Handle(SetHoldRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanHold)
            throw FlightPlanFunctionException.NotAvailable("HOLD", fdr.Callsign);

        var holdPoint = request.HoldPoint.Trim().ToUpperInvariant();
        if (holdPoint.Length == 0)
        {
            await PluginRequests.Send(
                pluginMessenger,
                "Hold",
                HoldPluginMessages.Mailbox,
                HoldPluginMessages.TerminateHold,
                new TerminateHoldPayload(fdr.Callsign),
                cancellationToken);
        }
        else
        {
            if (!IsOnRoute(fdr, holdPoint))
                throw new FlightPlanFunctionException($"'{holdPoint}' : not on route");

            await PluginRequests.Send(
                pluginMessenger,
                "Hold",
                HoldPluginMessages.Mailbox,
                HoldPluginMessages.InitiateHold,
                new InitiateHoldPayload(fdr.Callsign, holdPoint, ParseExitTime(request.ExitTime)),
                cancellationToken);
        }

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
    }

    static bool IsOnRoute(vatsys.FDP2.FDR fdr, string waypoint) =>
        fdr.ParsedRoute?.Any(segment => string.Equals(
            segment.Intersection?.Name, waypoint, StringComparison.OrdinalIgnoreCase)) ?? false;

    // The exit time is HHmm UTC: the next time that the clock shows it, or a time in the last hour (the controller can
    // type the exit time of a hold that the aircraft leaves now)
    DateTime? ParseExitTime(string text)
    {
        var value = text.Trim();
        if (value.Length == 0)
            return null;

        if (!DateTime.TryParseExact(value, "HHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new FlightPlanFunctionException($"'{value}' : invalid hold exit time");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var exitTime = DateTime.SpecifyKind(now.Date + time.TimeOfDay, DateTimeKind.Utc);
        if (exitTime < now.AddHours(-1))
            exitTime = exitTime.AddDays(1);

        return exitTime;
    }
}
