namespace EurocatFlightPlanWindow.Settings;

/// <summary>
/// The Flight Plan Window that opens: the window of this extension, or the vatSys window.
/// </summary>
/// <remarks>
/// A window that is open does not change. The selection applies to the next window that opens. The selection can
/// change on any thread.
/// </remarks>
public sealed class FlightPlanWindowSelection
{
    readonly FlightPlanWindowSettings _settings;
    readonly object _lock = new();
    volatile bool _isEurocatWindowEnabled;

    public FlightPlanWindowSelection(FlightPlanWindowSettings settings)
    {
        _settings = settings;
        _isEurocatWindowEnabled = settings.LoadIsEurocatWindowEnabled();
    }

    /// <summary>
    /// <c>true</c> if the window of this extension opens, and <c>false</c> if the vatSys window opens.
    /// </summary>
    public bool IsEurocatWindowEnabled => _isEurocatWindowEnabled;

    /// <summary>
    /// Selects the other window, and saves the selection.
    /// </summary>
    /// <returns><c>true</c> if the window of this extension is now selected.</returns>
    public bool Toggle()
    {
        lock (_lock)
        {
            var isEnabled = !_isEurocatWindowEnabled;
            _isEurocatWindowEnabled = isEnabled;
            _settings.SaveIsEurocatWindowEnabled(isEnabled);
            return isEnabled;
        }
    }
}
