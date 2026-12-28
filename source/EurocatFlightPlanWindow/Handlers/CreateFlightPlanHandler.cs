using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class CreateFlightPlanHandler(IMessenger messenger) : IRequestHandler<CreateFlightPlanRequest>
{
    public Task Handle(CreateFlightPlanRequest request, CancellationToken cancellationToken)
    {
        var f = request.Fields;
        var callsign = FlightPlanText.NormaliseCallsign(f.Acid);
        FlightPlanCreation.CheckCanCreate(callsign);
        var existed = FDP2.GetFDRIndex(callsign) != -1;

        FDP2.CreateFDR(callsign, f.Frul, f.Adep, f.Ades, FlightPlanText.OneLine(f.Rte), FlightPlanText.GetRemarks(f),
            f.Typ1, f.Typ2, f.Typ3, f.Equip1, f.Equip2, f.Tas, f.Rfl, f.Etd, f.Eet, "", f.Altn1);

        var created = FDP2.GetFDRs.LastOrDefault(fdr => fdr.Callsign == callsign)
            ?? throw new FlightPlanFunctionException($"'{callsign}' : FDR was not created");

        if (existed)
            FlightPlanInternals.SendFlightPlanChange(created);
        else
            FlightPlanInternals.SendNewFlightPlan(created);

        // The ASSR and the OPDATA typed while creating go to the new plan
        string? problem = null;
        var ssr = f.Assr.Trim();
        if (ssr != "")
        {
            try
            {
                FDP2.SetASSR(created, SystemData.ParseSsrCode(ssr));
            }
            catch (FlightPlanFunctionException ex)
            {
                problem = ex.Message;
            }
            catch (ArgumentException ex)
            {
                problem = ex.Message;
            }
        }

        var opData = f.Opdata.Trim();
        if (opData != "")
            FDP2.SetLabelData(created, opData);

        // The window shows the new plan, and then the problem with the ASSR
        messenger.Send(new ShowFlightPlanMessage(request.WindowId, created));
        if (problem is not null)
            throw new FlightPlanFunctionException(problem);

        return Task.CompletedTask;
    }
}
