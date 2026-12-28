using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class ModifyFlightPlanHandler(IMessenger messenger) : IRequestHandler<ModifyFlightPlanRequest>
{
    public Task Handle(ModifyFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);

        // MOD is available without jurisdiction. vatSys rejects the changes that it does not allow.
        if (!FlightPlanFunctionAvailability.For(fdr).CanModify)
            throw FlightPlanFunctionException.NotAvailable("MOD", fdr.Callsign);

        // Check the ASSR first, so that an error does not leave a modified flight plan behind
        var applySystemData = SystemData.Prepare(fdr, request.AssignedSsrCode, request.OpData);

        var f = request.Fields;
        FDP2.ModifyFDR(fdr, fdr.Callsign, f.Frul, f.Adep, f.Ades, FlightPlanText.OneLine(f.Rte),
            FlightPlanText.GetRemarks(f), f.Typ1, f.Typ2, f.Typ3, f.Equip1, f.Equip2, f.Tas, f.Rfl, f.Etd, f.Eet,
            f.Atd, f.Altn1);

        FlightPlanInternals.SendFlightPlanChange(fdr);
        applySystemData();

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}
