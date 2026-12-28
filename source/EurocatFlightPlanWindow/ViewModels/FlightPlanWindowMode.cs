namespace EurocatFlightPlanWindow.ViewModels;

/// <summary>
/// The function that the window does. Enter completes it, and Escape stops it. The window shows the flight plan in
/// <see cref="View"/>.
/// </summary>
public enum FlightPlanWindowMode
{
    View,

    /// <summary>CRE: the plan fields are editable, for a new flight plan.</summary>
    Create,

    /// <summary>MOD: the plan fields are editable.</summary>
    Modify,

    /// <summary>DEP: ATD is editable.</summary>
    Depart,

    /// <summary>PRL: the PRL field of the function fields is editable.</summary>
    PresentLevel,

    /// <summary>CFL: the CFL field of the function fields is editable.</summary>
    ClearedLevel,

    /// <summary>TMA: the runway, SID, and STAR fields of the function fields are editable.</summary>
    TerminalData,

    /// <summary>HOLD: the hold fields of the function fields are editable.</summary>
    Hold,

    /// <summary>CMC: the CM CONT and NDA fields of the function fields are editable.</summary>
    ContactCentre,

    /// <summary>HND/I: the handoff indicator field of the function fields is editable.</summary>
    HandoffIndicator
}
