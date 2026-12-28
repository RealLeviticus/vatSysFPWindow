using vatsys;
using States = vatsys.FDP2.FDR.FDRStates;

namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// The flight plan functions that the controller can use for a flight plan.
/// </summary>
/// <remarks>
/// The values are for a window that shows the flight plan, and does not edit it. The functions of panel C (PRL, MOD,
/// TMA, HOLD, and CFL) need neither jurisdiction nor a controller connection. The view model also turns the functions
/// off while the window edits the flight plan. The functions that vatSys cannot do (for example EST and BACK, which
/// need AIDC) are not here: the view keeps their buttons off.
/// </remarks>
public sealed record FlightPlanFunctionAvailability
{
    /// <summary>CRE: create a flight plan, with the one that the window shows as a template.</summary>
    public bool CanCreate { get; init; }

    /// <summary>MOD: modify the flight plan.</summary>
    public bool CanModify { get; init; }

    /// <summary>DEP: activate (depart) the flight plan.</summary>
    public bool CanDepart { get; init; }

    /// <summary>CDEP: cancel the departure of the flight plan.</summary>
    public bool CanCancelDeparture { get; init; }

    /// <summary>TMA: change the departure and arrival data (runways, SID, and STAR).</summary>
    public bool CanChangeTerminalData { get; init; }

    /// <summary>PRL and CFL: change the levels. Panel C does not need jurisdiction.</summary>
    public bool CanChangeLevels { get; init; }

    /// <summary>HOLD: initiate or terminate a hold, with the Hold plugin.</summary>
    public bool CanHold { get; init; }

    /// <summary>CMC: tell the aircraft to contact another centre, with the CPDLC plugin.</summary>
    public bool CanContactCentre { get; init; }

    /// <summary>CNL: cancel the flight plan.</summary>
    public bool CanCancel { get; init; }

    /// <summary>ACC: accept the handoff.</summary>
    public bool CanAccept { get; init; }

    /// <summary>HND: hand off the flight.</summary>
    public bool CanHandoff { get; init; }

    /// <summary>
    /// HND/I: change the handoff indicator (automatic or manual handoff), with the Auto Handoff extension. Only for an
    /// active flight plan.
    /// </summary>
    public bool CanChangeHandoffIndicator { get; init; }

    /// <summary>INHI: inhibit the flight plan, or stop inhibiting it.</summary>
    public bool CanInhibit { get; init; }

    /// <summary>
    /// <c>true</c> if the label and system data (ASSR and OPDATA) can change. The same as the system button of the
    /// vatSys window.
    /// </summary>
    public bool CanEditSystemData { get; init; }

    /// <summary>DCOU: decouple the flight plan from its track.</summary>
    public bool CanDecouple { get; init; }

    /// <summary>MCOU: couple the flight plan to the selected track.</summary>
    public bool CanCouple { get; init; }

    /// <summary>
    /// The functions for the flight plan, or for an empty window if <paramref name="fdr"/> is <c>null</c>.
    /// </summary>
    /// <remarks>
    /// The result depends on the network connection and the selected track. Get it again when they change.
    /// </remarks>
    public static FlightPlanFunctionAvailability For(FDP2.FDR? fdr)
    {
        var isValidAtc = Network.ValidATC;
        if (fdr is null)
            return new FlightPlanFunctionAvailability { CanCreate = isValidAtc };

        var hasPermission = fdr.HavePermission;
        var isOwn = isValidAtc && (hasPermission || !fdr.IsTracked);
        var hasDeparted = fdr.ATD != DateTime.MaxValue;

        // Panel C (PRL, MOD, TMA, HOLD, and CFL) needs neither jurisdiction nor a controller connection: only a
        // flight plan that is not finished. vatSys rejects the changes that it does not allow.
        var canUsePanelC = fdr.State != States.STATE_FINISHED;

        bool canCancel = isOwn;
        bool canDepart = false, canAccept = false, canHandoff = false, canInhibit = false;

        switch (fdr.State)
        {
            case States.STATE_INACTIVE:
                // DEP activates the flight plan manually.
                canDepart = isOwn;
                canCancel = false;
                break;
            case States.STATE_FINISHED:
                canCancel = false;
                break;
            case States.STATE_HANDOVER:
            case States.STATE_HANDOVER_FIRST:
                canAccept = isValidAtc;
                canInhibit = hasPermission;
                break;
            case States.STATE_INHIBITED:
                canInhibit = true;
                canAccept = isValidAtc;
                break;
            case States.STATE_SUSPENDED:
                break;
            case States.STATE_UNCONTROLLED:
                canAccept = isValidAtc;
                break;
            case States.STATE_PREACTIVE:
                canDepart = isOwn;
                break;
            case States.STATE_COORDINATED:
                canDepart = true;
                canInhibit = hasPermission;
                break;
            case States.STATE_CONTROLLED:
                canDepart = hasPermission;
                canHandoff = hasPermission;
                canInhibit = hasPermission;
                break;
        }

        var isCoupled = fdr.CoupledTrack is not null;
        var canEditSystemData = IsSystemDataEditable(fdr);

        return new FlightPlanFunctionAvailability
        {
            // CRE makes a new flight plan, with this flight plan as a template. It needs only the connection.
            CanCreate = isValidAtc,
            CanModify = canUsePanelC,
            CanDepart = canDepart,
            CanCancelDeparture = isOwn && hasDeparted && fdr.State != States.STATE_FINISHED,
            CanChangeTerminalData = canUsePanelC,
            CanChangeLevels = canUsePanelC,
            CanHold = canUsePanelC,
            CanContactCentre = isValidAtc && hasPermission && fdr.State == States.STATE_CONTROLLED,
            CanCancel = canCancel,
            CanAccept = canAccept,
            CanHandoff = canHandoff,
            CanChangeHandoffIndicator = IsActive(fdr),
            CanInhibit = canInhibit && isValidAtc,
            CanEditSystemData = canEditSystemData,
            CanDecouple = isCoupled,
            CanCouple = !isCoupled && (IsFreeRadarTrack(MMI.SelectedTrack) || fdr.InhibitAutoCouple)
        };
    }

    /// <summary>
    /// <c>true</c> if the flight plan is active: activated (for example, departed), and not finished.
    /// </summary>
    public static bool IsActive(FDP2.FDR fdr) => fdr.State is not (States.STATE_NULL or States.STATE_INACTIVE
        or States.STATE_PREACTIVE or States.STATE_FINISHED);

    /// <inheritdoc cref="CanEditSystemData"/>
    public static bool IsSystemDataEditable(FDP2.FDR fdr)
    {
        if (!fdr.HavePermission)
            return false;

        return fdr.State is States.STATE_HANDOVER or States.STATE_HANDOVER_FIRST or States.STATE_INHIBITED
            or States.STATE_PREACTIVE or States.STATE_COORDINATED or States.STATE_CONTROLLED;
    }

    /// <summary>
    /// <c>true</c> if the track is a radar track that is not coupled to a flight plan.
    /// </summary>
    public static bool IsFreeRadarTrack(Track? track) =>
        track is not null && track.Type == Track.TrackTypes.TRACK_TYPE_RADAR && track.GetFDR() is null;

    /// <summary>
    /// The text that the FPL field shows for the state of the flight plan.
    /// </summary>
    public static string GetStateText(States state) => state switch
    {
        States.STATE_INACTIVE => "NACT",
        States.STATE_FINISHED => "FIN",
        States.STATE_HANDOVER or States.STATE_HANDOVER_FIRST => "HND",
        States.STATE_INHIBITED => "INHI",
        States.STATE_SUSPENDED => "SUS",
        States.STATE_UNCONTROLLED => "UCTL",
        States.STATE_PREACTIVE => "PREA",
        States.STATE_COORDINATED => "COOR",
        States.STATE_CONTROLLED => "CONT",
        _ => ""
    };
}
