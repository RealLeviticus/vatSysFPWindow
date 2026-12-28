using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class SetPresentLevelHandler(IMessenger messenger) : IRequestHandler<SetPresentLevelRequest>
{
    public Task Handle(SetPresentLevelRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanChangeLevels)
            throw FlightPlanFunctionException.NotAvailable("PRL", fdr.Callsign);

        var level = request.Level.Trim();
        if (level.Length == 0)
            throw new FlightPlanFunctionException("'PRL' : level required");

        try
        {
            FDP2.SetPRL(fdr, level);
        }
        catch (Exception ex) when (ex is not FDRParseException)
        {
            throw new FlightPlanFunctionException($"'{level}' : invalid level");
        }

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}
