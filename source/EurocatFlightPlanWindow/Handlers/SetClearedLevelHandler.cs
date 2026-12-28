using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using vatsys;

namespace EurocatFlightPlanWindow.Handlers;

public class SetClearedLevelHandler(IMessenger messenger) : IRequestHandler<SetClearedLevelRequest>
{
    public Task Handle(SetClearedLevelRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Get(request.Callsign);
        if (!FlightPlanFunctionAvailability.For(fdr).CanChangeLevels)
            throw FlightPlanFunctionException.NotAvailable("CFL", fdr.Callsign);

        ClearedLevels.Set(fdr, request.Level);

        messenger.Send(new ShowFlightPlanMessage(request.WindowId, fdr));
        return Task.CompletedTask;
    }
}

/// <summary>
/// Sets the cleared level, for the CFL function.
/// </summary>
static class ClearedLevels
{
    // The lower level of a cleared level that is not a block
    const int NoLevel = -1;

    // The label shows a new CFL (the CFLHighlight colour) until the controller removes it. A change of the CFL in this
    // window removes it.
    static void RemoveNewClearedLevelHighlight(FDP2.FDR fdr)
    {
        if (MMI.FindTrack(fdr) is { } track)
            track.NewCFL = false;
    }

    public static void Set(FDP2.FDR fdr, string text)
    {
        var (lower, upper) = FlightPlanLevels.ParseClearedLevel(text);

        try
        {
            // Not a visual clearance. A level without a block is not a block of one level: vatSys (for example, its CFL
            // menu) gives it as the upper level, without a lower level (-1).
            if (upper is { } blockUpper)
                FDP2.SetCFL(fdr, lower, blockUpper, false);
            else
                FDP2.SetCFL(fdr, NoLevel, lower, false);
        }
        catch (Exception ex) when (ex is not FDRParseException)
        {
            throw new FlightPlanFunctionException($"'{text.Trim().ToUpperInvariant()}' : invalid level");
        }

        RemoveNewClearedLevelHighlight(fdr);
    }
}
