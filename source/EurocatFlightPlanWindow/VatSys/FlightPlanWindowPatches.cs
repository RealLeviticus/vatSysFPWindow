using System.Reflection;
using System.Windows.Forms;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.Settings;
using HarmonyLib;
using MediatR;
using vatsys;
using VatSysExtensions.Core;

namespace EurocatFlightPlanWindow.VatSys;

/// <summary>
/// Harmony patches that open the Flight Plan Window of this extension in place of the vatSys Flight Plan Window.
/// vatSys has no extension point for this window.
/// </summary>
/// <remarks>
/// <para>
/// All vatSys code opens the window with <c>MMI.OpenFPWindow</c>, thus the first patch is a prefix on that method. But
/// that method is small, and the JIT compiler can inline small methods. Then the patch does not run for that caller.
/// </para>
/// <para>
/// Thus, the second patch is a prefix on the <c>Load</c> event handler of the vatSys window. vatSys calls an event
/// handler through a delegate, which the JIT compiler does not inline. This patch finds a vatSys window that the first
/// patch did not stop, and replaces it before it shows.
/// </para>
/// <para>
/// The patches send <see cref="OpenFlightPlanWindowRequest"/> to open the window. If the window cannot open, or if
/// <see cref="FlightPlanWindowSelection.IsEurocatWindowEnabled"/> is <c>false</c>, the vatSys window opens.
/// </para>
/// </remarks>
public static class FlightPlanWindowPatches
{
    const string HarmonyId = $"{Extension.MailboxName}.window-patches";

    // The vatSys window is internal
    const string VatSysWindowTypeName = "vatsys.FlightPlanWindow";
    const string VatSysWindowLoadMethod = "FlightPlanWindow_Load";
    const string VatSysWindowFdrField = "_fdr";

    const string OpenMethod = "OpenFPWindow";

    // vatSys opens the window on the UI thread
    static IMediator? _mediator;
    static FlightPlanWindowSelection? _selection;
    static IErrorWindow _errorWindow = NullErrorWindow.Instance;
    static FieldInfo? _vatSysWindowFdrField;

    // True while the vatSys window opens because the window of this extension could not open
    [ThreadStatic]
    static bool _allowVatSysWindow;

    /// <exception cref="MissingMemberException">
    /// A vatSys member is not found (for example, after a vatSys update). Then no patch applies.
    /// </exception>
    public static void Apply(IMediator mediator, FlightPlanWindowSelection selection, IErrorWindow errorWindow)
    {
        // Find all members before the first patch, so that either all patches apply or none
        var openWithFdr = AccessTools.Method(typeof(MMI), OpenMethod, [typeof(FDP2.FDR)])
            ?? throw new MissingMemberException(nameof(MMI), OpenMethod);
        var openEmpty = AccessTools.Method(typeof(MMI), OpenMethod, Type.EmptyTypes)
            ?? throw new MissingMemberException(nameof(MMI), OpenMethod);

        var vatSysWindowType = typeof(MMI).Assembly.GetType(VatSysWindowTypeName)
            ?? throw new MissingMemberException(VatSysWindowTypeName);
        var vatSysWindowLoad = AccessTools.Method(vatSysWindowType, VatSysWindowLoadMethod)
            ?? throw new MissingMemberException(VatSysWindowTypeName, VatSysWindowLoadMethod);
        _vatSysWindowFdrField = AccessTools.Field(vatSysWindowType, VatSysWindowFdrField)
            ?? throw new MissingMemberException(VatSysWindowTypeName, VatSysWindowFdrField);

        _mediator = mediator;
        _selection = selection;
        _errorWindow = errorWindow;

        var harmony = new Harmony(HarmonyId);
        harmony.Patch(openWithFdr, prefix: Patch(nameof(OpenWithFdrPrefix)));
        harmony.Patch(openEmpty, prefix: Patch(nameof(OpenEmptyPrefix)));
        harmony.Patch(vatSysWindowLoad, prefix: Patch(nameof(VatSysWindowLoadPrefix)));
    }

    /// <summary>
    /// Removes the patches. Then the vatSys window opens.
    /// </summary>
    public static void Remove()
    {
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
        _mediator = null;
        _selection = null;
        _errorWindow = NullErrorWindow.Instance;
        _vatSysWindowFdrField = null;
    }

    static bool IsEnabled => _mediator is not null && _selection?.IsEurocatWindowEnabled == true;

    // A prefix that returns false stops the vatSys method

    static bool OpenWithFdrPrefix(FDP2.FDR? fdr) => !TryOpen(fdr);

    static bool OpenEmptyPrefix() => !TryOpen(null);

    // Returns false if the window cannot open. Then the vatSys window opens.
    static bool TryOpen(FDP2.FDR? fdr)
    {
        if (!IsEnabled || _allowVatSysWindow)
            return false;

        try
        {
            OpenWindow(fdr);
            return true;
        }
        catch (Exception ex)
        {
            // An exception that is not caught here goes to the vatSys code that opens the window
            _errorWindow.Show($"Cannot open the Flight Plan Window. The vatSys window opens. {ex.Message}");
            _allowVatSysWindow = true;
            return false;
        }
    }

    static void VatSysWindowLoadPrefix(object __instance)
    {
        if (_allowVatSysWindow)
        {
            // The window of this extension could not open, thus keep this vatSys window
            _allowVatSysWindow = false;
            return;
        }

        if (!IsEnabled || __instance is not Form vatSysWindow)
            return;

        try
        {
            OpenWindow(_vatSysWindowFdrField?.GetValue(vatSysWindow) as FDP2.FDR);

            // The vatSys window is in its Show call. Do not show it, and close it after that call returns.
            vatSysWindow.Opacity = 0;
            vatSysWindow.BeginInvoke(new Action(() =>
            {
                try
                {
                    vatSysWindow.Close();
                    vatSysWindow.Dispose();
                }
                catch (Exception ex)
                {
                    _errorWindow.Show($"Cannot close the vatSys Flight Plan Window: {ex.Message}");
                }
            }));
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot open the Flight Plan Window. The vatSys window opens. {ex.Message}");
        }
    }

    // vatSys expects the window to be open when MMI.OpenFPWindow returns. The handler does not wait for anything, so
    // the request completes on this thread.
    static void OpenWindow(FDP2.FDR? fdr)
    {
        var mediator = _mediator ?? throw new InvalidOperationException("The patches are not applied");
        mediator.Send(new OpenFlightPlanWindowRequest(fdr?.Callsign)).GetAwaiter().GetResult();
    }

    static HarmonyMethod Patch(string methodName) => new(typeof(FlightPlanWindowPatches), methodName);
}
