using System.ComponentModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using vatsys;
using VatSysExtensions.Core;
using VatSysExtensions.Windows;
using Mode = EurocatFlightPlanWindow.ViewModels.FlightPlanWindowMode;

namespace EurocatFlightPlanWindow.ViewModels;

/// <summary>
/// The state of a Flight Plan Window: the fields, the function that the window does, and the functions that the
/// controller can use.
/// </summary>
/// <remarks>
/// <para>
/// The view model does not do the flight plan functions. Each button sends a MediatR request (see
/// <see cref="Contracts"/>), and a handler does the function. The handlers send messages back to the window (see
/// <see cref="Messages"/>): <see cref="ShowFlightPlanMessage"/> to show a flight plan, and
/// <see cref="FlightPlanWindowErrorMessage"/> to show an error.
/// </para>
/// <para>
/// A function with fields (for example CFL) is a mode: its button selects it, and shows its fields in the function
/// fields row (H1 to H7). Enter sends the request of the function, and Escape stops it. A function without fields
/// (for example ACC) sends its request when the controller clicks its button.
/// </para>
/// <para>
/// Make the view model on the UI thread. The messages can come on any thread, and the view model moves them to the UI
/// thread. The window disposes the view model when it closes.
/// </para>
/// </remarks>
public sealed partial class FlightPlanViewModel : ObservableObject, IDisposable,
    IRecipient<ShowFlightPlanMessage>,
    IRecipient<FlightPlanWindowErrorMessage>,
    IRecipient<FlightPlanUpdatedMessage>,
    IRecipient<FlightPlanDeletedMessage>,
    IRecipient<NetworkConnectionChangedMessage>,
    IRecipient<SelectedTrackChangedMessage>
{
    readonly Guid _windowId;
    readonly IWindowHandle _windowHandle;
    readonly IMediator _mediator;
    readonly IMessenger _messenger;
    readonly IErrorWindow _errorWindow;
    readonly TimeProvider _timeProvider;
    readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    // CRTE: the window enters a route on the ASD. The points of the last route that CRTE gave, while RTE has it.
    readonly object _routeEntryOwner = new();
    RoutePoint[] _enteredRoutePoints = [];
    string? _enteredRouteText;

    // The fields that CRE and MOD edit
    readonly FieldViewModel[] _planFields;

    // The fields of the function fields row. The functions show some of them.
    readonly FieldViewModel[] _functionFields;

    // The function fields that vatSys has no data for, or that only show data
    readonly FieldViewModel[] _displayOnlyFunctionFields;

    // The messages can come on any thread. They read the flight plan that the window shows.
    volatile FDP2.FDR? _fdr;

    Mode _mode = Mode.View;
    FlightPlanFunctionAvailability _availability = FlightPlanFunctionAvailability.For(null);
    CancellationTokenSource? _findCancellation;
    bool _isFindPending;
    string? _graphicRouteCallsign;
    int _isUpdateQueued;

    // The values that the window shows, from the last time it loaded the flight plan. NOT CURRENT compares the flight
    // plan with them.
    FlightPlanFieldValues _shownValues = FlightPlanFieldValues.Empty;

    // The ACID of the flight plan that the window shows. ESCAPE puts it back.
    string _shownAcid = "";
    bool _disposed;
    
    public FieldViewModel FlightPlanState { get; } = new();
    public FieldViewModel ControllingSector { get; } = new();
    public FieldViewModel PreviousSsrCode { get; } = new();
    public FieldViewModel AssignedSsrCode { get; } = new(maxLength: 5, allowedCharacters: "[0-7Aa]");
    public FieldViewModel OpData { get; } = new();
    public FieldViewModel ActualTimeOfDeparture { get; } = new(maxLength: 4, allowedCharacters: "[0-9]");
    
    public FieldViewModel AircraftId { get; } = new(maxLength: 7);
    public FieldViewModel FlightRules { get; } = new(maxLength: 1);
    public FieldViewModel Typ1 { get; } = new(maxLength: 2, allowedCharacters: "[0-9]");
    public FieldViewModel Typ2 { get; } = new(maxLength: 4);
    public FieldViewModel Typ3 { get; } = new(maxLength: 1);
    public FieldViewModel DepartureAirport { get; } = new(maxLength: 4);
    public FieldViewModel EstimatedTimeOfDeparture { get; } = new(maxLength: 4, allowedCharacters: "[0-9]");
    public FieldViewModel DestinationAirport { get; } = new(maxLength: 4);
    public FieldViewModel RequestedFlightLevel { get; } = new(maxLength: 3);
    
    public FieldViewModel Route { get; } = new();
    public FieldViewModel Remarks { get; } = new();

    public FieldViewModel FlightType { get; } = new(maxLength: 1);
    public FieldViewModel Equip1 { get; } = new();
    public FieldViewModel Equip2 { get; } = new();
    public FieldViewModel TrueAirspeed { get; } = new(maxLength: 4, allowedCharacters: "[0-9]");
    public FieldViewModel EstimatedElapsedTime { get; } = new(maxLength: 4, allowedCharacters: "[0-9]");
    public FieldViewModel Alternate { get; } = new(maxLength: 4);
    public FieldViewModel Alternate2 { get; } = new(maxLength: 4);
    public FieldViewModel Registration { get; } = new(maxLength: 7);
    
    public FieldViewModel PilotReportedLevel { get; } = new(maxLength: 3, allowedCharacters: "[0-9]");
    
    /// <summary>The cleared level: lll, or lllBuuu for a block clearance.</summary>
    public FieldViewModel ClearedFlightLevel { get; } = new(maxLength: 7, allowedCharacters: "[0-9Bb]");

    public FieldViewModel ArrivalRunway { get; } = new(maxLength: 3);
    public FieldViewModel DepartureRunway { get; } = new(maxLength: 3);
    public FieldViewModel Sid { get; } = new(maxLength: 7);
    public FieldViewModel Star { get; } = new(maxLength: 7);
    public FieldViewModel HoldPoint { get; } = new(maxLength: 5);
    public FieldViewModel HoldExitTime { get; } = new(maxLength: 4, allowedCharacters: "[0-9]");
    
    /// <summary>The centre that the aircraft must log on to (CM logon).</summary>
    public FieldViewModel CPDLCContact { get; } = new(maxLength: 4);

    /// <summary>
    /// The next data authority, from the CPDLC plugin. The controller can change it, for simulation.
    /// </summary>
    public FieldViewModel NextDataAuthority { get; } = new(maxLength: 4);

    /// <summary>The handoff indicator: A for automatic handoff, M for manual.</summary>
    public FieldViewModel AutoHandoffIndicator { get; } = new(maxLength: 1, allowedCharacters: "[AMam]");

    /// <summary>
    /// All the fields of the window.
    /// </summary>
    public IReadOnlyList<FieldViewModel> Fields { get; }

    /// <summary>
    /// The seven places of the function fields row. The selected function shows its fields here.
    /// </summary>
    [ObservableProperty] IReadOnlyList<FunctionFieldSlot> _functionFieldSlots = FunctionFieldSlot.Empty;

    // ---- labels ---------------------------------------------------------------

    /// <summary>
    /// The stage of the flight plan (N/M). vatSys has no flight plans with more than one stage.
    /// </summary>
    public string Stage => "1/1";

    [ObservableProperty] string _updateTime = "00:00:00";
    [ObservableProperty] string _errorMessage = "";
    [ObservableProperty] bool _hasError;

    /// <summary>
    /// <c>true</c> if the data that the window shows is obsolete: the flight plan changed (for example, another
    /// controller changed it) after the window showed it. The window does not refresh the fields by itself.
    /// </summary>
    [ObservableProperty] bool _isNotCurrent;

    /// <summary>
    /// The function that the window does. The button of the function looks pressed.
    /// </summary>
    [ObservableProperty] Mode _activeMode = Mode.View;

    // ---- functions with fields (modes) -----------------------------------------

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CreateCommand))] bool _canCreate;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CreateRouteCommand))] bool _canCreateRoute;

    /// <summary>
    /// CRTE: <c>true</c> while a click on an ASD adds a point to the route of the new flight plan.
    /// </summary>
    [ObservableProperty] bool _isEnteringRoute;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ModifyCommand))] bool _canModify;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(DepartCommand))] bool _canDepart;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(PresentLevelCommand))] bool _canSetPresentLevel;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ClearedLevelCommand))] bool _canSetClearedLevel;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(TmaCommand))] bool _canSetTmaData;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(HoldCommand))] bool _canHold;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ContactCentreCommand))] bool _canSetCpdlcData;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(HandoffIndicatorCommand))] bool _canChangeAutohandoffStatus;
    
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CancelDepartureCommand))] bool _canCancelDeparture;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CancelCommand))] bool _canCancel;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(AcceptCommand))] bool _canAccept;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(HandoffCommand))] bool _canHandoff;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(InhibitCommand))] bool _canInhibit;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(DecoupleCommand))] bool _canDecouple;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(CoupleCommand))] bool _canCouple;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ToggleRouteCommand))] bool _canToggleRoute;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(EnterCommand))] bool _canEnter;

    /// <param name="windowId">Identifies the window in the requests and the messages.</param>
    /// <param name="fdr">The flight plan to show, or <c>null</c> for an empty window.</param>
    /// <param name="windowHandle">The window that shows the view model.</param>
    /// <param name="mediator">Sends the flight plan functions to their handlers.</param>
    /// <param name="messenger">Receives the messages from the handlers and from vatSys.</param>
    /// <param name="errorWindow">Shows the errors that the window cannot show in its message area.</param>
    /// <param name="timeProvider">Gives the update time.</param>
    public FlightPlanViewModel(
        Guid windowId,
        FDP2.FDR? fdr,
        IWindowHandle windowHandle,
        IMediator mediator,
        IMessenger messenger,
        IErrorWindow errorWindow,
        TimeProvider timeProvider)
    {
        _windowId = windowId;
        _windowHandle = windowHandle;
        _mediator = mediator;
        _messenger = messenger;
        _errorWindow = errorWindow;
        _timeProvider = timeProvider;

        _planFields = [FlightRules, Typ1, Typ2, Typ3, DepartureAirport, EstimatedTimeOfDeparture, DestinationAirport, RequestedFlightLevel, Route, Remarks, Equip1, Equip2, TrueAirspeed, EstimatedElapsedTime, Alternate, Registration];
        _functionFields = [PilotReportedLevel, ClearedFlightLevel, ArrivalRunway, DepartureRunway, Sid, Star, HoldPoint, HoldExitTime, CPDLCContact, NextDataAuthority, AutoHandoffIndicator];
        _displayOnlyFunctionFields = [];
        Fields = [AircraftId, ..GetFieldsExceptAcid(FlightPlanFieldValues.Empty).Select(f => f.Field), .._functionFields];

        foreach (var field in Fields)
        {
            field.PropertyChanged += OnFieldPropertyChanged;
        }

        LoadFdr(fdr);

        // WPF controls in the window can get the keyboard focus only after the window shows
        _windowHandle.Shown += OnWindowShown;
        _messenger.RegisterAll(this);
    }

    // =====================================================================
    //  Showing the flight plan
    // =====================================================================

    /// <summary>
    /// Shows the flight plan, or clears the window if <paramref name="fdr"/> is <c>null</c>. The window stops the
    /// function that it does.
    /// </summary>
    void LoadFdr(FDP2.FDR? fdr)
    {
        if (!ReferenceEquals(fdr, _fdr))
        {
            HideGraphicRoute();
        }

        _fdr = fdr;
        _mode = Mode.View;

        // An empty window keeps the callsign that was typed (for example, a callsign that has no flight plan)
        AircraftId.Set(fdr?.Callsign ?? AircraftId.Text);
        _shownAcid = AircraftId.Text;

        LoadFieldData();
        StampUpdateTime();
        RefreshState();
    }

    /// <summary>
    /// Copies the data of the flight plan to the fields, except ACID. The window is then current.
    /// </summary>
    /// <remarks>
    /// The window does not refresh the fields when the flight plan changes. It shows NOT CURRENT. See
    /// <see cref="Receive(FlightPlanUpdatedMessage)"/>.
    /// </remarks>
    void LoadFieldData()
    {
        var values = _shownValues = _fdr is { } fdr ? FlightPlanFieldValues.FromFdr(fdr) : FlightPlanFieldValues.Empty;

        foreach (var (field, value) in GetFieldsExceptAcid(values))
        {
            field.Set(value);
        }

        IsNotCurrent = false;
    }

    (FieldViewModel Field, string Value)[] GetFieldsExceptAcid(FlightPlanFieldValues v) =>
    [
        (FlightPlanState, v.Fpl), (ControllingSector, v.Csec), (PreviousSsrCode, v.Pssr), (AssignedSsrCode, v.Assr), (OpData, v.Opdata), (ActualTimeOfDeparture, v.Atd),
        (FlightRules, v.Frul), (Typ1, v.Typ1), (Typ2, v.Typ2), (Typ3, v.Typ3), (DepartureAirport, v.Adep), (EstimatedTimeOfDeparture, v.Etd),
        (DestinationAirport, v.Ades), (RequestedFlightLevel, v.Rfl), (Route, v.Rte), (Remarks, v.Other), (FlightType, v.Ftyp), (Equip1, v.Equip1),
        (Equip2, v.Equip2), (TrueAirspeed, v.Tas), (EstimatedElapsedTime, v.Eet), (Alternate, v.Altn1), (Alternate2, v.Altn2), (Registration, v.Regn)
    ];

    /// <summary>
    /// The text that the controller typed in the fields.
    /// </summary>
    FlightPlanFieldValues GetFieldValues() => new()
    {
        Fpl = FlightPlanState.Text, Csec = ControllingSector.Text, Pssr = PreviousSsrCode.Text, Assr = AssignedSsrCode.Text, Opdata = OpData.Text, Atd = ActualTimeOfDeparture.Text,
        Acid = AircraftId.Text, Frul = FlightRules.Text, Typ1 = Typ1.Text, Typ2 = Typ2.Text, Typ3 = Typ3.Text, Adep = DepartureAirport.Text,
        Etd = EstimatedTimeOfDeparture.Text, Ades = DestinationAirport.Text, Rfl = RequestedFlightLevel.Text, Rte = Route.Text, Other = Remarks.Text, Ftyp = FlightType.Text,
        Equip1 = Equip1.Text, Equip2 = Equip2.Text, Tas = TrueAirspeed.Text, Eet = EstimatedElapsedTime.Text, Altn1 = Alternate.Text,
        Altn2 = Alternate2.Text, Regn = Registration.Text
    };

    void StampUpdateTime()
    {
        UpdateTime = _fdr is null ? "00:00:00" : _timeProvider.GetUtcNow().ToString("HH:mm:ss");
    }

    /// <summary>
    /// The one place that derives the state of every button and field from the mode and the flight plan.
    /// </summary>
    void RefreshState()
    {
        var fdr = _fdr;
        var a = _availability = FlightPlanFunctionAvailability.For(fdr);
        var isViewing = _mode == Mode.View && !_isFindPending;

        // A new callsign in ACID: the buttons are on, and a function shows the new flight plan before it starts. Then
        // the function checks if it is available for that flight plan.
        var hasPendingAcid = isViewing && HasPendingAcid;
        bool CanUse(bool isAvailable) => isViewing && (isAvailable || hasPendingAcid);

        // The button of the selected function stays available, so that a click stops the function
        bool CanSelect(Mode mode, bool isAvailable) => _mode == mode || CanUse(isAvailable);

        ActiveMode = _mode;

        // ---- functions with fields ----
        // CRE takes the callsign in ACID as the callsign of the new flight plan
        CanCreate = _mode == Mode.Create || (isViewing && a.CanCreate) || (hasPendingAcid && Network.ValidATC);
        CanCreateRoute = _mode == Mode.Create && GraphicRouteEntry.IsAvailable;
        if (_mode != Mode.Create)
        {
            StopRouteEntry();
        }

        CanModify = CanSelect(Mode.Modify, a.CanModify);
        CanDepart = CanSelect(Mode.Depart, a.CanDepart);
        CanSetPresentLevel = CanSelect(Mode.PresentLevel, a.CanChangeLevels);
        CanSetClearedLevel = CanSelect(Mode.ClearedLevel, a.CanChangeLevels);
        CanSetTmaData = CanSelect(Mode.TerminalData, a.CanChangeTerminalData);
        CanHold = CanSelect(Mode.Hold, a.CanHold);
        CanSetCpdlcData = CanSelect(Mode.ContactCentre, a.CanContactCentre);
        CanChangeAutohandoffStatus = CanSelect(Mode.HandoffIndicator, a.CanChangeHandoffIndicator);

        // ---- functions without fields ----
        CanCancelDeparture = CanUse(a.CanCancelDeparture);
        CanCancel = CanUse(a.CanCancel);
        CanAccept = CanUse(a.CanAccept);
        CanHandoff = CanUse(a.CanHandoff);
        CanInhibit = CanUse(a.CanInhibit);
        CanDecouple = CanUse(a.CanDecouple);
        CanCouple = CanUse(a.CanCouple);
        CanToggleRoute = _mode == Mode.View && (fdr is not null || hasPendingAcid);
        CanEnter = !_isFindPending;

        // ---- fields ----
        var isEditingPlan = _mode is Mode.Create or Mode.Modify;
        foreach (var field in _planFields)
        {
            field.IsEditable = isEditingPlan;
        }

        // CRE from an empty window: the controller types the callsign of the new flight plan too
        AircraftId.IsEditable = _mode is Mode.View or Mode.Create;
        ActualTimeOfDeparture.IsEditable = _mode == Mode.Depart;
        // The fields are off unless MOD (or CRE) is selected. MOD changes the system data only with jurisdiction.
        AssignedSsrCode.IsEditable = _mode == Mode.Create || (_mode == Mode.Modify && a.CanEditSystemData);
        OpData.IsEditable = _mode == Mode.Create || (_mode == Mode.Modify && a.CanEditSystemData);

        // Display only: vatSys has no data behind them, or the data is derived
        FlightPlanState.IsEditable = false;
        ControllingSector.IsEditable = false;
        PreviousSsrCode.IsEditable = false;
        FlightType.IsEditable = false;
        Alternate2.IsEditable = false;

        // ---- function fields ----
        if (!IsFunctionWithFields(_mode))
        {
            FunctionFieldSlots = FunctionFieldSlot.Empty;
        }

        var shownFields = FunctionFieldSlots.Select(slot => slot.Field).OfType<FieldViewModel>().ToHashSet();
        foreach (var field in _functionFields)
        {
            field.IsEditable = shownFields.Contains(field) && !_displayOnlyFunctionFields.Contains(field);
        }
    }

    static bool IsFunctionWithFields(Mode mode) => mode is Mode.PresentLevel or Mode.ClearedLevel
        or Mode.TerminalData or Mode.Hold or Mode.ContactCentre or Mode.HandoffIndicator;

    // A new callsign in ACID changes which functions the controller can select. See HasPendingAcid.
    void OnFieldPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (ReferenceEquals(sender, AircraftId) && e.PropertyName == nameof(FieldViewModel.Text) && _mode == Mode.View)
        {
            RefreshState();
        }
    }

    // =====================================================================
    //  Functions with fields
    // =====================================================================

    // CRE: Create a flight plan, with the flight plan that the window shows as a template
    [RelayCommand(CanExecute = nameof(CanCreate))]
    Task Create() => Guard(() => ToggleMode(Mode.Create, BeginCreate));

    // MOD: Modify the flight plan
    [RelayCommand(CanExecute = nameof(CanModify))]
    Task Modify() => Guard(() => AfterAcid("MOD", a => a.CanModify, () => ToggleMode(Mode.Modify, BeginModify)));

    // DEP: Activate the flight plan manually, with the ATD
    [RelayCommand(CanExecute = nameof(CanDepart))]
    Task Depart() => Guard(() => AfterAcid("DEP", a => a.CanDepart, () => ToggleMode(Mode.Depart, BeginDepart)));

    // PRL: Change the last level that the pilot reported
    [RelayCommand(CanExecute = nameof(CanSetPresentLevel))]
    Task PresentLevel() => Guard(() => AfterAcid(
        "PRL", a => a.CanChangeLevels, () => ToggleMode(Mode.PresentLevel, BeginPresentLevel)));

    // CFL: Change the cleared level
    [RelayCommand(CanExecute = nameof(CanSetClearedLevel))]
    Task ClearedLevel() => Guard(() => AfterAcid(
        "CFL", a => a.CanChangeLevels, () => ToggleMode(Mode.ClearedLevel, BeginClearedLevel)));

    // TMA: Change the departure and arrival data
    [RelayCommand(CanExecute = nameof(CanSetTmaData))]
    Task Tma() => Guard(() => AfterAcid(
        "TMA", a => a.CanChangeTerminalData, () => ToggleMode(Mode.TerminalData, BeginTerminalData)));

    // HOLD: Initiate a hold, or show the hold, with the Hold plugin
    [RelayCommand(CanExecute = nameof(CanHold))]
    Task Hold() => Guard(() => AfterAcid("HOLD", a => a.CanHold, () => ToggleMode(Mode.Hold, BeginHold)));

    // CMC: Tell the aircraft to contact another centre, with the CPDLC plugin
    [RelayCommand(CanExecute = nameof(CanSetCpdlcData))]
    Task ContactCentre() => Guard(() => AfterAcid(
        "CMC", a => a.CanContactCentre, () => ToggleMode(Mode.ContactCentre, BeginContactCentre)));

    // HND/I: Change the handoff indicator (A for automatic handoff, M for manual), with the Auto Handoff extension
    [RelayCommand(CanExecute = nameof(CanChangeAutohandoffStatus))]
    Task HandoffIndicator() => Guard(() => AfterAcid(
        "HND/I", a => a.CanChangeHandoffIndicator, () => ToggleMode(Mode.HandoffIndicator, BeginHandoffIndicator)));

    // The button of a function is a toggle: a click while the function is selected stops the function
    async Task ToggleMode(Mode mode, Func<Task> begin)
    {
        if (_mode == mode)
        {
            LeaveEditMode();
        }
        else
        {
            await begin();
        }

        // A toggle button changes its own state when it is clicked. Only RefreshState changes the mode. Thus, send
        // the state again, so that the buttons show the mode.
        OnPropertyChanged(nameof(ActiveMode));
    }

    async Task BeginCreate()
    {
        ClearError();
        var callsign = FlightPlanText.NormaliseCallsign(AircraftId.Text);
        if (!await Send(new BeginCreateFlightPlanRequest(_windowId, AircraftId.Text, _fdr?.Callsign)))
        {
            RefreshState();
            return;
        }

        // A different callsign was typed over a loaded plan. Start from an empty plan, and do not copy the plan of the
        // other aircraft.
        if (_fdr is not null && _fdr.Callsign != callsign)
        {
            LoadFdr(null);
        }

        AircraftId.Set(callsign);
        _mode = Mode.Create;
        RefreshState();

        // A flight plan that is a template gives everything except the data of that flight: CLEAR clears the rest
        AssignedSsrCode.Set("");
        PreviousSsrCode.Set("");
        EstimatedTimeOfDeparture.Set("");
        TrueAirspeed.Set("");
        Registration.Set("");
        OpData.Set("");
        ActualTimeOfDeparture.Set("");
        SetDefaults(onlyEmpty: true);
        if (callsign == "")
        {
            AircraftId.Focus();
        }
        else
        {
            Typ2.Focus();
        }
    }

    // CRTE: Enter the route of the new flight plan on an ASD, the same as the graphic reroute: from ADEP direct to ADES
    // at first. A click on CRTE again, or a middle click on the ASD, stops it without a change.
    [RelayCommand(CanExecute = nameof(CanCreateRoute))]
    void CreateRoute() => Protect(() =>
    {
        if (IsEnteringRoute)
        {
            StopRouteEntry();
            return;
        }

        ClearError();
        var departure = GraphicRouteEntry.FindAerodrome(DepartureAirport.Text);
        var destination = GraphicRouteEntry.FindAerodrome(DestinationAirport.Text);
        if (departure is null || destination is null)
        {
            var field = departure is null ? DepartureAirport : DestinationAirport;
            ShowError(field.Text.Trim() == ""
                ? $"'{(departure is null ? "ADEP" : "ADES")}' : aerodrome required"
                : $"'{field.Text.Trim().ToUpperInvariant()}' : aerodrome not found");
            return;
        }

        // The route that CRTE gave before, if RTE still has it
        RoutePoint[] points = Route.Text == _enteredRouteText ? _enteredRoutePoints : [];

        GraphicRouteEntry.Start(
            _routeEntryOwner,
            [departure, .. points, destination],
            route => OnUiThread(() => SetEnteredRoute(route)),
            () => OnUiThread(() => IsEnteringRoute = false));
        IsEnteringRoute = true;
    });

    void StopRouteEntry()
    {
        if (!IsEnteringRoute)
        {
            return;
        }

        GraphicRouteEntry.Stop(_routeEntryOwner);
        IsEnteringRoute = false;
    }

    // The new route, from ADEP to ADES: RTE has the points between them, with DCT between the points
    void SetEnteredRoute(IReadOnlyList<RoutePoint> route)
    {
        IsEnteringRoute = false;
        if (_mode != Mode.Create)
        {
            return;
        }

        _enteredRoutePoints = [.. route.Skip(1).Take(route.Count - 2)];
        Route.Text = _enteredRoutePoints.Length == 0
            ? "DCT"
            : string.Join(" DCT ", _enteredRoutePoints.Select(point => point.Name));
        _enteredRouteText = Route.Text;
    }

    // The values of a new flight plan
    void SetDefaults(bool onlyEmpty)
    {
        SetDefault(Typ1, "1");
        SetDefault(FlightRules, "I");
        SetDefault(Equip1, "G");
        SetDefault(Equip2, "C");

        void SetDefault(FieldViewModel field, string value)
        {
            if (!onlyEmpty || field.Text.Trim() is "" or "0")
            {
                field.Set(value);
            }
        }
    }

    async Task BeginModify()
    {
        ClearError();
        if (_fdr is not { } fdr || !await Send(new BeginModifyFlightPlanRequest(_windowId, fdr.Callsign)))
        {
            RefreshState();
            return;
        }

        AircraftId.Set(fdr.Callsign);
        LoadFieldData();
        _mode = Mode.Modify;
        RefreshState();
        Route.Focus();
    }

    Task BeginDepart()
    {
        if (_fdr is null)
        {
            RefreshState();
            return Task.CompletedTask;
        }

        ClearError();
        _mode = Mode.Depart;
        RefreshState();
        ActualTimeOfDeparture.Focus();
        ActualTimeOfDeparture.SelectAll();
        return Task.CompletedTask;
    }

    Task BeginPresentLevel()
    {
        if (_fdr is { } fdr)
        {
            PilotReportedLevel.Set(FlightPlanLevels.PresentLevel(fdr));
            BeginFunction(Mode.PresentLevel, PilotReportedLevel, FunctionFieldSlot.Row(new FunctionFieldSlot("PRL", PilotReportedLevel, 3)));
        }

        return Task.CompletedTask;
    }

    Task BeginClearedLevel()
    {
        if (_fdr is { } fdr)
        {
            ClearedFlightLevel.Set(FlightPlanLevels.ClearedLevel(fdr));
            BeginFunction(Mode.ClearedLevel, ClearedFlightLevel, FunctionFieldSlot.Row(new FunctionFieldSlot("CFL", ClearedFlightLevel, 7)));
        }

        return Task.CompletedTask;
    }

    Task BeginTerminalData()
    {
        if (_fdr is { } fdr)
        {
            LoadTerminalFields(fdr);
            BeginFunction(Mode.TerminalData, ArrivalRunway, FunctionFieldSlot.Row(ArwySlot, DrwySlot, SidSlot, StarSlot));
        }

        return Task.CompletedTask;
    }

    FunctionFieldSlot ArwySlot => new("ARWY", ArrivalRunway, 3);
    FunctionFieldSlot DrwySlot => new("DRWY", DepartureRunway, 3);
    FunctionFieldSlot SidSlot => new("SID", Sid, 7);
    FunctionFieldSlot StarSlot => new("STAR", Star, 7);

    void LoadTerminalFields(FDP2.FDR fdr)
    {
        var data = TerminalData.Read(fdr);
        ArrivalRunway.Set(data.ArrivalRunway);
        DepartureRunway.Set(data.DepartureRunway);
        Sid.Set(data.Sid);
        Star.Set(data.Star);
    }

    async Task BeginHold()
    {
        if (_fdr is not { } fdr)
        {
            return;
        }

        HoldPoint.Set("");
        HoldExitTime.Set("");
        BeginFunction(Mode.Hold, HoldPoint, FunctionFieldSlot.Row(
            new FunctionFieldSlot("HOLD POINT", HoldPoint, 5),
            new FunctionFieldSlot("HOLD EXIT TIME", HoldExitTime, 4)));

        // The controller can type while the Hold plugin replies. Then keep what they typed.
        var hold = await Send(new GetHoldRequest(_windowId, fdr.Callsign));
        if (hold is null || _mode != Mode.Hold || !ReferenceEquals(fdr, _fdr))
        {
            return;
        }

        if (!HoldPoint.IsModified)
        {
            HoldPoint.Set(hold.WaypointName);
        }

        if (!HoldExitTime.IsModified)
        {
            HoldExitTime.Set(hold.ExitTime?.ToUniversalTime().ToString("HHmm"));
        }
    }

    async Task BeginContactCentre()
    {
        if (_fdr is not { } fdr)
        {
            return;
        }

        CPDLCContact.Set("");
        NextDataAuthority.Set("");
        BeginFunction(Mode.ContactCentre, CPDLCContact, FunctionFieldSlot.Row(
            new FunctionFieldSlot("CM CONT", CPDLCContact, 4),
            new FunctionFieldSlot("NDA", NextDataAuthority, 4)));

        var nextDataAuthority = await Send(new GetNextDataAuthorityRequest(_windowId, fdr.Callsign));
        // The controller can type while the CPDLC plugin replies. Then keep what they typed.
        if (nextDataAuthority is not null && _mode == Mode.ContactCentre && ReferenceEquals(fdr, _fdr) &&
            !NextDataAuthority.IsModified)
        {
            NextDataAuthority.Set(nextDataAuthority);
        }
    }

    async Task BeginHandoffIndicator()
    {
        if (_fdr is not { } fdr)
        {
            return;
        }

        AutoHandoffIndicator.Set("");
        BeginFunction(Mode.HandoffIndicator, AutoHandoffIndicator, FunctionFieldSlot.Row(
            new FunctionFieldSlot("HND/I", AutoHandoffIndicator, 1)));

        var isAutomatic = await Send(new GetHandoffIndicatorRequest(_windowId, fdr.Callsign));
        if (isAutomatic is null || _mode != Mode.HandoffIndicator || !ReferenceEquals(fdr, _fdr) || AutoHandoffIndicator.IsModified)
        {
            return;
        }

        AutoHandoffIndicator.Set(isAutomatic.Value ? "A" : "M");
        AutoHandoffIndicator.SelectAll();
    }

    // Selects a function, and shows its fields in the function fields row
    void BeginFunction(Mode mode, FieldViewModel focus, IReadOnlyList<FunctionFieldSlot> slots)
    {
        ClearError();
        _mode = mode;
        FunctionFieldSlots = slots;
        RefreshState();
        focus.Focus();
        focus.SelectAll();
    }

    /// <summary>
    /// Stops the function, and shows the stored plan again.
    /// </summary>
    void LeaveEditMode()
    {
        ClearError();

        // CRE can change ACID. The window shows the flight plan of before again.
        AircraftId.Set(_shownAcid);
        LoadFdr(_fdr is { } fdr && FDP2.GetFDRs.Contains(fdr) ? fdr : null);
    }

    // =====================================================================
    //  Enter / Escape / Clear
    // =====================================================================

    // ENTER: Checks and does the function, and shows the flight plan
    [RelayCommand(CanExecute = nameof(CanEnter))]
    Task Enter() => Guard(EnterPressed);

    async Task EnterPressed()
    {
        ClearError();
        if (_mode == Mode.View)
        {
            await EnterCallsign();
            return;
        }

        if (_mode == Mode.Create)
        {
            await Send(new CreateFlightPlanRequest(_windowId, GetFieldValues()));
            return;
        }

        if (_fdr is not { } fdr)
        {
            LeaveEditMode();
            return;
        }

        var callsign = fdr.Callsign;
        IRequest request = _mode switch
        {
            Mode.Modify => new ModifyFlightPlanRequest(
                _windowId,
                callsign,
                GetFieldValues(),
                AssignedSsrCode.IsEditable && AssignedSsrCode.IsModified ? AssignedSsrCode.Text : null,
                OpData.IsEditable && OpData.IsModified ? OpData.Text : null),
            Mode.Depart => new DepartFlightPlanRequest(_windowId, callsign, ActualTimeOfDeparture.Text),
            Mode.PresentLevel => new SetPresentLevelRequest(_windowId, callsign, PilotReportedLevel.Text),
            Mode.ClearedLevel => new SetClearedLevelRequest(_windowId, callsign, ClearedFlightLevel.Text),
            Mode.TerminalData => new UpdateTerminalDataRequest(_windowId, callsign, ChangedTerminalData()),
            Mode.Hold => new SetHoldRequest(_windowId, callsign, HoldPoint.Text, HoldExitTime.Text),
            Mode.ContactCentre => new ContactCentreRequest(
                _windowId, callsign, ChangedFunctionField(CPDLCContact), ChangedFunctionField(NextDataAuthority)),
            Mode.HandoffIndicator => new SetHandoffIndicatorRequest(_windowId, callsign, AutoHandoffIndicator.Text),
            _ => throw new InvalidOperationException($"Enter is not handled in {_mode}")
        };

        await Send(request);
    }

    // The text of a function field that the function shows, and that the controller changed, or null
    string? ChangedFunctionField(FieldViewModel field) =>
        field.IsEditable && field.IsModified ? field.Text : null;

    TerminalDataValues ChangedTerminalData() => new(
        ChangedFunctionField(ArrivalRunway),
        ChangedFunctionField(DepartureRunway),
        ChangedFunctionField(Sid),
        ChangedFunctionField(Star));

    // ENTER while no function is selected: Show the flight plan of the callsign in ACID. The same callsign shows the
    // flight plan again, with the current data (after NOT CURRENT).
    async Task EnterCallsign()
    {
        var callsign = FlightPlanText.NormaliseCallsign(AircraftId.Text);
        if (callsign == "")
        {
            return;
        }

        await Find(callsign);
    }

    async Task Find(string callsign)
    {
        CancelFind();
        var cancellation = _findCancellation = new CancellationTokenSource();

        _isFindPending = true;
        RefreshState();

        try
        {
            await Send(new FindFlightPlanRequest(_windowId, callsign), cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // ESCAPE, CLEAR, or a new search stopped the search
        }
        finally
        {
            if (_findCancellation == cancellation)
            {
                _findCancellation = null;
                _isFindPending = false;
                if (!_disposed)
                {
                    RefreshState();
                }
            }

            cancellation.Dispose();
        }
    }

    void CancelFind()
    {
        if (_findCancellation is not { } cancellation)
        {
            return;
        }

        _findCancellation = null;
        _isFindPending = false;
        cancellation.Cancel();
    }

    // ESCAPE: Stops the function, and drops the changes
    [RelayCommand]
    void Escape() => Protect(EscapePressed);

    void EscapePressed()
    {
        CancelFind();
        ClearError();

        // Escape drops the changes, and shows the flight plan again. It does not clear the details. While no function
        // is selected, a callsign that was typed in ACID goes back to the callsign of the flight plan that the window
        // shows.
        if (_mode != Mode.View)
        {
            LeaveEditMode();
        }
        else
        {
            AircraftId.Set(_shownAcid);
            RefreshState();
        }

        AircraftId.Focus();
    }

    // CLEAR: Clears all the fields except ACID, and sets the default values of a new flight plan
    [RelayCommand]
    void Clear() => Protect(ClearAll);

    void ClearAll()
    {
        CancelFind();
        ClearError();

        if (_mode is Mode.Create or Mode.Modify)
        {
            // Stay in the function, so that the controller can type the plan again. CRE also clears the system data.
            foreach (var field in _planFields)
            {
                field.Set("");
            }

            if (_mode == Mode.Create)
            {
                AssignedSsrCode.Set("");
                OpData.Set("");
            }

            SetDefaults(onlyEmpty: false);
            Typ2.Focus();
            return;
        }

        var acid = AircraftId.Text;
        LoadFdr(null);
        AircraftId.Set(acid);
        SetDefaults(onlyEmpty: false);
        AircraftId.Focus();
    }

    // =====================================================================
    //  Functions without fields
    // =====================================================================

    // CDEP: Cancel the departure
    [RelayCommand(CanExecute = nameof(CanCancelDeparture))]
    Task CancelDeparture() => Guard(() => AfterAcid(
        "CDEP",
        a => a.CanCancelDeparture,
        () => SendFunction(callsign => new CancelDepartureRequest(_windowId, callsign))));

    // CNL: Cancel the flight plan
    [RelayCommand(CanExecute = nameof(CanCancel))]
    Task Cancel() => Guard(() => AfterAcid(
        "CNL", a => a.CanCancel, () => SendFunction(callsign => new CancelFlightPlanRequest(_windowId, callsign))));

    // ACC: Accept the handoff
    [RelayCommand(CanExecute = nameof(CanAccept))]
    Task Accept() => Guard(() => AfterAcid(
        "ACC", a => a.CanAccept, () => SendFunction(callsign => new AcceptJurisdictionRequest(_windowId, callsign))));

    // HND: Hand off the flight
    [RelayCommand(CanExecute = nameof(CanHandoff))]
    Task Handoff() => Guard(() => AfterAcid(
        "HND", a => a.CanHandoff, () => SendFunction(callsign => new OpenHandoffMenuRequest(_windowId, callsign))));

    // INHI: Inhibit the flight plan, or stop inhibiting it
    [RelayCommand(CanExecute = nameof(CanInhibit))]
    Task Inhibit() => Guard(() => AfterAcid(
        "INHI", a => a.CanInhibit, () => SendFunction(callsign => new ToggleInhibitRequest(_windowId, callsign))));

    // DCOU: Decouple the flight plan from its track
    [RelayCommand(CanExecute = nameof(CanDecouple))]
    Task Decouple() => Guard(() => AfterAcid(
        "DCOU", a => a.CanDecouple, () => SendFunction(callsign => new DecoupleRequest(_windowId, callsign))));

    // MCOU: Couple the flight plan to the selected track
    [RelayCommand(CanExecute = nameof(CanCouple))]
    Task Couple() => Guard(() => AfterAcid(
        "MCOU", a => a.CanCouple, () => SendFunction(callsign => new CoupleRequest(_windowId, callsign))));

    // RTE: Show or hide the graphic route
    [RelayCommand(CanExecute = nameof(CanToggleRoute))]
    Task ToggleRoute() => Guard(() => AfterAcid("RTE", _ => true, ToggleGraphicRoute));

    async Task ToggleGraphicRoute()
    {
        if (_graphicRouteCallsign is not null)
        {
            HideGraphicRoute();
            return;
        }

        if (_fdr is not { } fdr)
        {
            return;
        }

        ClearError();
        if (await Send(new ShowGraphicRouteRequest(_windowId, fdr.Callsign)))
        {
            _graphicRouteCallsign = fdr.Callsign;
        }
    }

    void HideGraphicRoute()
    {
        if (_graphicRouteCallsign is not { } callsign)
        {
            return;
        }

        _graphicRouteCallsign = null;
        _ = Send(new HideGraphicRouteRequest(callsign));
    }

    /// <summary>
    /// <c>true</c> if the controller typed a callsign in ACID that is not the callsign of the flight plan that the
    /// window shows, while no function is selected.
    /// </summary>
    bool HasPendingAcid =>
        _mode == Mode.View && AircraftId.IsModified &&
        FlightPlanText.NormaliseCallsign(AircraftId.Text) is { Length: > 0 } callsign && callsign != _fdr?.Callsign;

    // A function button while a new callsign is in ACID: show the flight plan of the callsign first, then do the
    // function for it, if the function is available for that flight plan
    async Task AfterAcid(string function, Func<FlightPlanFunctionAvailability, bool> isAvailable, Func<Task> action)
    {
        if (HasPendingAcid)
        {
            var callsign = FlightPlanText.NormaliseCallsign(AircraftId.Text);
            await Find(callsign);

            // FIND shows the error if there is no flight plan
            if (_fdr?.Callsign != callsign || _mode != Mode.View)
            {
                return;
            }

            if (!isAvailable(_availability))
            {
                ShowError(FlightPlanFunctionException.NotAvailable(function, callsign).Message);
                return;
            }
        }

        await action();
    }

    // Sends a function for the flight plan that the window shows
    Task SendFunction(Func<string, FlightPlanFunctionRequest> createRequest)
    {
        if (_fdr is not { } fdr)
        {
            return Task.CompletedTask;
        }

        ClearError();
        return Send(createRequest(fdr.Callsign));
    }

    // =====================================================================
    //  Requests
    // =====================================================================

    // FlightPlanWindowErrorBehaviour shows the errors of the functions in the message area. An exception that is not
    // caught in a command stops vatSys, so show the other errors in the vatSys error window.
    async Task Send(IRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            await _mediator.Send(request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"An error occurred in the Flight Plan Window: {ex.Message}");
        }
    }

    async Task<TResponse?> Send<TResponse>(IRequest<TResponse> request)
    {
        try
        {
            return await _mediator.Send(request);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"An error occurred in the Flight Plan Window: {ex.Message}");
            return default;
        }
    }

    // =====================================================================
    //  Messages
    // =====================================================================

    public void Receive(ShowFlightPlanMessage message)
    {
        if (message.WindowId == _windowId)
        {
            OnUiThread(() => LoadFdr(message.Fdr));
        }
    }

    public void Receive(FlightPlanWindowErrorMessage message)
    {
        if (message.WindowId == _windowId)
        {
            OnUiThread(() => ShowError(message.Message));
        }
    }

    // NOT CURRENT: Another controller, or vatSys, changed the flight plan. The window does not refresh the fields: it
    // shows NOT CURRENT until it shows the flight plan again (for example, ENTER on the same ACID). The buttons follow
    // the flight plan.
    //
    // vatSys updates a flight plan often. Do the check on the thread of the message, and queue at most one update.
    public void Receive(FlightPlanUpdatedMessage message)
    {
        if (!ReferenceEquals(message.Fdr, _fdr) || Interlocked.Exchange(ref _isUpdateQueued, 1) == 1)
        {
            return;
        }

        OnUiThread(() =>
        {
            Volatile.Write(ref _isUpdateQueued, 0);
            if (!ReferenceEquals(message.Fdr, _fdr) || _fdr is not { } fdr)
            {
                return;
            }

            // Only a change to the data that the window shows makes it obsolete
            if (FlightPlanFieldValues.FromFdr(fdr) != _shownValues)
            {
                IsNotCurrent = true;
            }

            RefreshState();
        });
    }

    public void Receive(FlightPlanDeletedMessage message)
    {
        if (!ReferenceEquals(message.Fdr, _fdr))
        {
            return;
        }

        OnUiThread(() =>
        {
            if (ReferenceEquals(message.Fdr, _fdr))
            {
                LoadFdr(null);
            }
        });
    }

    public void Receive(NetworkConnectionChangedMessage message)
    {
        OnUiThread(() =>
        {
            CancelFind();
            LoadFdr(null);
        });
    }

    public void Receive(SelectedTrackChangedMessage message)
    {
        // The selected track changes only the couple buttons
        if (_fdr is not null)
        {
            OnUiThread(RefreshState);
        }
    }

    // The view binds to this view model, thus change it on the UI thread
    void OnUiThread(Action action)
    {
        if (_disposed)
        {
            return;
        }

        if (_dispatcher.CheckAccess())
        {
            Protect(action);
            return;
        }

        _dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_disposed)
            {
                Protect(action);
            }
        }));
    }

    // An exception that is not caught on the UI thread stops vatSys
    void Protect(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"An error occurred in the Flight Plan Window: {ex.Message}");
        }
    }

    // The commands run on the UI thread. An exception that a command does not catch stops vatSys.
    async Task Guard(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"An error occurred in the Flight Plan Window: {ex.Message}");
        }
    }

    void ShowError(string message)
    {
        ErrorMessage = message;
        HasError = true;
        AircraftId.HasError = true;
    }

    void ClearError()
    {
        if (!HasError)
        {
            return;
        }

        ErrorMessage = "";
        HasError = false;
        AircraftId.HasError = false;
    }

    void OnWindowShown(object? sender, EventArgs e) => AircraftId.Focus();

    // =====================================================================
    //  Teardown
    // =====================================================================

    /// <summary>
    /// Stops receiving the messages, and hides the graphic route. The window calls this method when it closes.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _windowHandle.Shown -= OnWindowShown;
        _messenger.UnregisterAll(this);
        foreach (var field in Fields)
        {
            field.PropertyChanged -= OnFieldPropertyChanged;
        }

        CancelFind();
        HideGraphicRoute();
        StopRouteEntry();
    }
}
