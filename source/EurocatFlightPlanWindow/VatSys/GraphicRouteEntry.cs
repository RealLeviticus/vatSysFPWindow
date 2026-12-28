using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Forms;
using HarmonyLib;
using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;
using vatsys;
using VatSysExtensions.Core;

namespace EurocatFlightPlanWindow.VatSys;

/// <summary>
/// A point of a route that CRTE draws: an aerodrome, a named point, or a lat/long.
/// </summary>
public sealed record RoutePoint(string Name, Coordinate Position);

/// <summary>
/// CRTE: Enters the route of a new flight plan with the mouse, the same as the vatSys graphic reroute.
/// </summary>
/// <remarks>
/// <para>
/// The ASDs show the route (at first, ADEP direct to ADES) and the X cursor. The first left click must be on a point
/// of the route: the reroute starts from it. Each left click then adds the nearest named point (or the lat/long of the
/// click), and a BRL goes from the last point to the cursor. A left click on a later point of the route (for example,
/// ADES) ends the reroute, and gives the new route. A middle click stops without a change. A click that is not
/// possible (for example, a first click that is not on the route) shows a vatSys error, and stops.
/// </para>
/// <para>
/// The vatSys graphic reroute needs the track of a flight plan, and a new flight plan has none. Thus, Harmony patches
/// on the ASD take the clicks and draw the route while CRTE is on. They use the same vatSys methods, tolerance
/// (6 pixels), brushes, and BRL as the graphic reroute. While CRTE is off, the ASD does not change.
/// </para>
/// <para>
/// Only one window can enter a route at a time. When another window starts, the first window stops.
/// </para>
/// </remarks>
public static class GraphicRouteEntry
{
    const string HarmonyId = $"{Extension.MailboxName}.graphic-route-entry";

    // The ASD and the BRL are internal
    const string AsdTypeName = "vatsys.ASDControlDX";
    const string BrlTypeName = "vatsys.BRL";
    const string BrlLabelTypeName = "vatsys.BRLLabelType";

    // The graphic reroute uses a geographic BRL
    const int GeographicBrlLabel = 2;

    // The same tolerance as the vatSys graphic reroute
    const double TolerancePixels = 6;

    // The ASD draws the label of a route point 20 pixels to the right of the point
    const float LabelOffset = 20;

    static Type? _asdType;
    static MethodInfo? _convertScreenToLatLong;
    static MethodInfo? _convertLatLongToScreen;
    static MethodInfo? _getRenderParams;
    static MethodInfo? _beginInteractive;
    static MethodInfo? _endInteractive;
    static MethodInfo? _paintBrl;
    static MethodInfo? _paintBrls;

    // true if the ASD draws the reroute in its upper tools layer (after the BRLs), the same as the graphic reroute.
    // Else, it draws the reroute with the routes.
    static bool _drawsRerouteWithTools;
    static ConstructorInfo? _newBrl;
    static object? _geographicBrlLabel;
    static MethodInfo? _setBrlEnd;
    static MethodInfo? _updateBrl;
    static FieldInfo? _range;
    static FieldInfo? _renderSize;
    static FieldInfo? _deviceContext;
    static FieldInfo? _routeBrush;
    static FieldInfo? _rerouteBrush;
    static FieldInfo? _font;
    static FieldInfo? _fontWidth;
    static FieldInfo? _fontHeight;
    static FieldInfo? _cursorLatLong;
    static IErrorWindow _errorWindow = NullErrorWindow.Instance;

    // The ASD calls the patches on the UI thread, and draws on its render thread. Thus, the state is replaced, never
    // changed.
    static volatile Session? _session;

    sealed record Session(
        object Owner,
        RoutePoint[] Route,
        Action<IReadOnlyList<RoutePoint>> OnFinished,
        Action OnStopped)
    {
        // The point of the route that the reroute starts from, after the first click
        public int? Start { get; init; }

        // The points that were clicked after the start
        public RoutePoint[] Added { get; init; } = [];

        // The BRL from the last point to the cursor
        public object? Brl { get; init; }
    }

    /// <summary>
    /// <c>true</c> if the patch applied. Then CRTE is available.
    /// </summary>
    public static bool IsAvailable { get; private set; }

    /// <exception cref="MissingMemberException">
    /// A vatSys member is not found (for example, after a vatSys update). Then CRTE is not available.
    /// </exception>
    public static void Apply(IErrorWindow errorWindow)
    {
        var assembly = typeof(MMI).Assembly;
        var asdType = assembly.GetType(AsdTypeName) ?? throw new MissingMemberException(AsdTypeName);
        var brlType = assembly.GetType(BrlTypeName) ?? throw new MissingMemberException(BrlTypeName);
        var brlLabelType = assembly.GetType(BrlLabelTypeName) ?? throw new MissingMemberException(BrlLabelTypeName);

        MethodInfo Method(Type type, string name, Type[]? parameters = null) =>
            AccessTools.Method(type, name, parameters) ?? throw new MissingMemberException(type.FullName, name);

        FieldInfo Field(string name) =>
            AccessTools.Field(asdType, name) ?? throw new MissingMemberException(AsdTypeName, name);

        var mouseDown = Method(asdType, "ASD_MouseDown");
        var mouseMove = Method(asdType, "ASD_MouseMove");
        var paintRoutes = Method(asdType, "PaintRoutes");
        var render = Method(asdType, "Render", Type.EmptyTypes);
        _paintBrls = Method(asdType, "PaintBRLs");

        _convertScreenToLatLong = Method(asdType, "ConvertScreenToLL");
        _getRenderParams = Method(asdType, "GetRenderParams", [typeof(bool)]);
        _convertLatLongToScreen = Method(asdType, "ConvertLLToScreen",
            [typeof(Coordinate), _getRenderParams.ReturnType]);
        _paintBrl = Method(asdType, "PaintBRL");

        // The interactive function shows the X cursor on the ASD, the same as the graphic reroute
        _beginInteractive = Method(asdType, "BeginInteractiveFunction", Type.EmptyTypes);
        _endInteractive = Method(asdType, "EndInteractiveFunction", Type.EmptyTypes);

        _newBrl = brlType.GetConstructor([typeof(Coordinate), brlLabelType])
            ?? throw new MissingMemberException(BrlTypeName, ".ctor");
        _geographicBrlLabel = Enum.ToObject(brlLabelType, GeographicBrlLabel);
        _setBrlEnd = Method(brlType, "SetEndLocation", [typeof(Coordinate)]);
        _updateBrl = Method(brlType, "Update", Type.EmptyTypes);

        _range = Field("range");
        _renderSize = Field("renderSize");
        _deviceContext = Field("dc");
        _routeBrush = Field("routeBrush");
        _rerouteBrush = Field("dynToolBrush");
        _font = Field("fontFormat");
        _fontWidth = Field("MainFontWidth");
        _fontHeight = Field("MainFontHeight");
        _cursorLatLong = Field("CursorLatLong");
        _asdType = asdType;
        _errorWindow = errorWindow;

        var harmony = new Harmony(HarmonyId);
        harmony.Patch(mouseDown, prefix: Patch(nameof(MouseDownPrefix)));

        harmony.Patch(mouseMove, postfix: Patch(nameof(MouseMovePostfix)));

        // The ASD draws the graphic route with the routes, and the reroute after the BRLs. The ASD calls PaintBRLs only
        // if it has BRLs: thus, the transpiler adds the call after it.
        harmony.Patch(paintRoutes, postfix: Patch(nameof(PaintRoutesPostfix)));
        try
        {
            harmony.Patch(render, transpiler: Patch(nameof(RenderTranspiler)));
        }
        catch (Exception)
        {
            _drawsRerouteWithTools = false;
        }

        IsAvailable = true;
    }

    static HarmonyMethod Patch(string name) => new(typeof(GraphicRouteEntry), name);

    public static void Remove()
    {
        End(_session);
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        IsAvailable = false;
        _errorWindow = NullErrorWindow.Instance;
    }

    /// <summary>
    /// Starts to enter a route. The window that entered a route before stops.
    /// </summary>
    /// <param name="owner">The window. <see cref="Stop"/> takes the same object.</param>
    /// <param name="route">The route to change: at least the departure and the destination aerodromes.</param>
    /// <param name="onFinished">Receives the new route, when the controller clicks a later point of the route.</param>
    /// <param name="onStopped">Called when the entry stops without a new route, without <see cref="Stop"/>.</param>
    public static void Start(
        object owner,
        IReadOnlyList<RoutePoint> route,
        Action<IReadOnlyList<RoutePoint>> onFinished,
        Action onStopped)
    {
        var previous = _session;
        _session = new Session(owner, [.. route], onFinished, onStopped);
        previous?.OnStopped();

        if (previous is null)
            SetInteractiveCursor(true);
    }

    /// <summary>
    /// Stops the route entry of <paramref name="owner"/>, without a new route.
    /// </summary>
    public static void Stop(object owner)
    {
        if (_session is { } session && session.Owner == owner)
            End(session);
    }

    static void End(Session? session)
    {
        if (session is null || _session != session)
            return;

        _session = null;
        SetInteractiveCursor(false);
    }

    /// <summary>
    /// The aerodrome with the ICAO code, if the dataset knows it.
    /// </summary>
    public static RoutePoint? FindAerodrome(string icao)
    {
        icao = icao.Trim().ToUpperInvariant();
        if (icao.Length != 4)
            return null;

        try
        {
            return Airspace2.GetAirport(icao) is { LatLong: { } position } ? new RoutePoint(icao, position) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Shows the X cursor on every ASD while a route is entered, the same as the graphic reroute does
    static void SetInteractiveCursor(bool isInteractive)
    {
        if (_asdType is null || (isInteractive ? _beginInteractive : _endInteractive) is not { } method)
            return;

        foreach (var asd in FindAsds())
        {
            void Set() => method.Invoke(asd, []);

            if (asd.InvokeRequired)
                asd.BeginInvoke((Action)Set);
            else
                Set();
        }
    }

    static IEnumerable<Control> FindAsds()
    {
        var pending = new Stack<Control>(Application.OpenForms.Cast<Control>());
        while (pending.Count > 0)
        {
            var control = pending.Pop();
            if (_asdType!.IsInstanceOfType(control))
                yield return control;

            foreach (Control child in control.Controls)
                pending.Push(child);
        }
    }

    // A prefix that returns false stops the ASD from handling the click
    static bool MouseDownPrefix(object __instance, MouseEventArgs __1)
    {
        if (_session is not { } session)
            return true;

        try
        {
            switch (__1.Button)
            {
                case MouseButtons.Left:
                    Click(session, __instance, __1.X, __1.Y);
                    return false;

                // The same as the graphic reroute: the middle button cancels
                case MouseButtons.Middle:
                    Cancel(session);
                    return false;

                default:
                    return true;
            }
        }
        catch (Exception ex)
        {
            // The same as the graphic reroute: the error goes to the vatSys errors, and the reroute stops. An exception
            // here would go to the ASD.
            ShowError(ex);
            Cancel(session);
            return false;
        }
    }

    // The same steps as the vatSys graphic reroute (MMI.AddGraphicReroutePoint)
    static void Click(Session session, object asd, int x, int y)
    {
        var renderParams = _getRenderParams!.Invoke(asd, [false]);
        var position = (Coordinate)_convertScreenToLatLong!.Invoke(asd, [new Vector2(x, y), renderParams]);

        // The range is the width of the ASD, in nautical miles
        var width = ((Size2)_renderSize!.GetValue(asd)).Width;
        var tolerance = width > 0 ? (double)_range!.GetValue(asd) / width * TolerancePixels : 0;

        int? FindOnRoute(int from)
        {
            for (var i = from; i < session.Route.Length; i++)
            {
                if (Conversions.CalculateDistance(position, session.Route[i].Position) < tolerance)
                    return i;
            }

            return null;
        }

        // The first click starts the reroute from a point of the route
        if (session.Start is not { } start)
        {
            if (FindOnRoute(0) is not { } index)
                throw new Exception("Reroute must start from route");

            _session = session with { Start = index, Brl = NewBrl(session.Route[index].Position) };
            return;
        }

        // A click on a later point of the route ends the reroute there
        if (FindOnRoute(start + 1) is { } end)
        {
            End(session);
            session.OnFinished([.. session.Route.Take(start + 1), .. session.Added, .. session.Route.Skip(end)]);
            return;
        }

        var point = Airspace2.FindIntersection(position, tolerance) is { Name.Length: > 0 } intersection
            ? new RoutePoint(intersection.Name, intersection.LatLong)
            : new RoutePoint(FormatLatLong(position), position);

        _session = session with { Added = [.. session.Added, point], Brl = NewBrl(point.Position) };
    }

    static void Cancel(Session session)
    {
        End(session);
        session.OnStopped();
    }

    static void ShowError(Exception ex)
    {
        try
        {
            ex.Source = "ASD";
            Errors.Add(ex, "");
        }
        catch (Exception)
        {
            _errorWindow.Show(ex.Message);
        }
    }

    static object NewBrl(Coordinate from)
    {
        var brl = _newBrl!.Invoke([from, _geographicBrlLabel]);
        _setBrlEnd!.Invoke(brl, [from]);
        _updateBrl!.Invoke(brl, []);
        return brl;
    }

    // The BRL follows the cursor, the same as the BRL of the graphic reroute
    static void MouseMovePostfix(object __instance)
    {
        if (_session?.Brl is not { } brl || _cursorLatLong!.GetValue(__instance) is not Coordinate cursor)
            return;

        try
        {
            _setBrlEnd!.Invoke(brl, [cursor]);
            _updateBrl!.Invoke(brl, []);
        }
        catch (Exception)
        {
            // The BRL is not essential
        }
    }

    /// <summary>
    /// The lat/long of a route point, in degrees and minutes: for example 3444S13837E.
    /// </summary>
    public static string FormatLatLong(Coordinate position)
    {
        static (int Degrees, int Minutes) Split(double value)
        {
            var minutes = (int)Math.Round(Math.Abs(value) * 60, MidpointRounding.AwayFromZero);
            return (minutes / 60, minutes % 60);
        }

        var (latDegrees, latMinutes) = Split(position.Latitude);
        var (lonDegrees, lonMinutes) = Split(position.Longitude);

        return string.Format(CultureInfo.InvariantCulture, "{0:00}{1:00}{2}{3:000}{4:00}{5}",
            latDegrees, latMinutes, position.Latitude < 0 ? 'S' : 'N',
            lonDegrees, lonMinutes, position.Longitude < 0 ? 'W' : 'E');
    }

    // Adds PaintReroute(this, renderParams, clickSpots) after the BRLs of Render. The branch that skips the BRLs (no
    // BRLs) goes to the new call. Without the call to PaintBRLs, the instructions do not change.
    static IEnumerable<CodeInstruction> RenderTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = instructions.ToList();
        var index = list.FindIndex(instruction => instruction.Calls(_paintBrls!));

        // The call is PaintBRLs(renderParams, brls, clickSpots): ldarg.0, the 3 arguments, and the call
        if (index < 4 || index + 1 >= list.Count || !list[index - 4].IsLdarg(0))
        {
            _drawsRerouteWithTools = false;
            return list;
        }

        var renderParams = list[index - 3];
        var clickSpots = list[index - 1];
        var next = list[index + 1];

        var call = new CodeInstruction(OpCodes.Ldarg_0);
        call.labels.AddRange(next.labels);
        call.blocks.AddRange(next.blocks);
        next.labels.Clear();
        next.blocks.Clear();

        list.InsertRange(index + 1,
        [
            call,
            new CodeInstruction(renderParams.opcode, renderParams.operand),
            new CodeInstruction(clickSpots.opcode, clickSpots.operand),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(GraphicRouteEntry), nameof(PaintReroute))),
        ]);

        _drawsRerouteWithTools = true;
        return list;
    }

    // The graphic route of the flight plan: the lines of the route, and the names of the points. An exception would
    // stop the ASD from drawing.
    static void PaintRoutesPostfix(object __instance, object __0, object __2)
    {
        PaintRoute(__instance, __0);

        // Without the transpiler, the reroute is drawn above the graphic route
        if (!_drawsRerouteWithTools)
            PaintReroute(__instance, __0, __2);
    }

    // The same as the ASD draws a graphic route: a square at each point, a line between the points, and a label 20
    // pixels to the right of each point, with a line from the point to it
    static void PaintRoute(object asd, object renderParams)
    {
        if (_session is not { } session)
            return;

        try
        {
            if (_deviceContext!.GetValue(asd) is not DeviceContext dc ||
                _routeBrush!.GetValue(asd) is not Brush brush)
            {
                return;
            }

            var font = _font!.GetValue(asd) as TextFormat;
            var fontWidth = (int)_fontWidth!.GetValue(asd);
            var fontHeight = (int)_fontHeight!.GetValue(asd);

            Vector2? previous = null;
            foreach (var point in session.Route)
            {
                var screen = ToScreen(asd, renderParams, point.Position);

                var marker = new RectangleF(screen.X, screen.Y, 0, 0);
                marker.Inflate(3, 3);
                dc.FillRectangle(marker, brush);

                var label = new Vector2(screen.X + LabelOffset, screen.Y);
                dc.DrawLine(screen, label, brush);
                if (font is not null)
                {
                    dc.DrawText(point.Name, font,
                        new RectangleF(label.X, label.Y, point.Name.Length * fontWidth, fontHeight), brush);
                }

                if (previous is { } from)
                    dc.DrawLine(from, screen, brush);

                previous = screen;
            }
        }
        catch (Exception)
        {
            // Drawing is not essential
        }
    }

    // The reroute: the lines from the start through the points that were clicked, and the BRL to the cursor. The same
    // as the ASD draws the graphic reroute.
    static void PaintReroute(object asd, object renderParams, object clickSpots)
    {
        if (_session is not { Start: { } start } session)
            return;

        try
        {
            if (_deviceContext!.GetValue(asd) is not DeviceContext dc ||
                _rerouteBrush!.GetValue(asd) is not Brush brush)
            {
                return;
            }

            dc.AntialiasMode = AntialiasMode.PerPrimitive;

            var previous = ToScreen(asd, renderParams, session.Route[start].Position);
            foreach (var point in session.Added)
            {
                var screen = ToScreen(asd, renderParams, point.Position);
                dc.DrawLine(previous, screen, brush);
                previous = screen;
            }

            if (session.Brl is { } brl)
                _paintBrl!.Invoke(asd, [renderParams, clickSpots, brl, -1]);
        }
        catch (Exception)
        {
            // Drawing is not essential
        }
    }

    static Vector2 ToScreen(object asd, object renderParams, Coordinate position) =>
        (Vector2)_convertLatLongToScreen!.Invoke(asd, [position, renderParams]);
}
