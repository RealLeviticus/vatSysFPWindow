using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using vatsys;
using States = vatsys.FDP2.FDR.FDRStates;

namespace EurocatFlightPlanWindow.Handlers;

public class CancelFlightPlanHandler(IMessenger messenger) : IRequestHandler<CancelFlightPlanRequest>
{
    public Task Handle(CancelFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!fdr.HavePermission && fdr.IsTracked)
            throw new FDRParseException(FDRParseException.CONT_FP_EXISTS, fdr.Callsign);

        var message = fdr.State <= States.STATE_COORDINATED
            ? $"This will deactivate the FDR for {fdr.Callsign}."
            : $"This will finish the FDR for {fdr.Callsign}.";

        if (FlightPlanInternals.Confirm($"Cancel {fdr.Callsign}?", message))
            FDP2.CancelFDR(fdr, sendEst: true);

        // The other windows that show the flight plan are then NOT CURRENT. This window shows the new data.
        messenger.Send(new FlightPlanUpdatedMessage(fdr));
        if (FDP2.GetFDRs.Contains(fdr))
            messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));

        return Task.CompletedTask;
    }
}
