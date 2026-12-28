namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// The controller selected the other Flight Plan Window. The recipients can receive this message on any thread.
/// </summary>
/// <param name="IsEurocatWindowEnabled">
/// <c>true</c> if the window of this extension opens, and <c>false</c> if the vatSys window opens.
/// </param>
public record FlightPlanWindowSelectionChangedMessage(bool IsEurocatWindowEnabled);
