namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// The window shows the error in its message area.
/// </summary>
/// <param name="WindowId">The window that shows the error.</param>
/// <param name="Message">The error.</param>
public record FlightPlanWindowErrorMessage(Guid WindowId, string Message);
