using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class BeginCreateFlightPlanHandler : IRequestHandler<BeginCreateFlightPlanRequest, bool>
{
    public Task<bool> Handle(BeginCreateFlightPlanRequest request, CancellationToken cancellationToken)
    {
        // CRE starts from an empty window too. The controller can type the callsign while creating: ENTER checks it.
        var callsign = FlightPlanText.NormaliseCallsign(request.Callsign);
        if (callsign != "")
            FlightPlanCreation.CheckCanReplace(callsign);

        return Task.FromResult(true);
    }
}

static class FlightPlanCreation
{
    // A controller can create a flight plan over the plan of the same callsign only if they have permission
    public static void CheckCanReplace(string callsign)
    {
        if (FlightPlanLookup.Find(callsign) is { HavePermission: false })
            throw new FDRParseException(FDRParseException.CONT_FP_EXISTS, callsign);
    }

    public static void CheckCanCreate(string callsign)
    {
        if (callsign == "")
            throw new FDRParseException(FDRParseException.NOT_VALID_CALLSIGN, callsign);

        CheckCanReplace(callsign);
    }
}
