namespace EurocatFlightPlanWindow;

/// <summary>
/// The keys of the windows that the extension opens with the <c>WindowManager</c>.
/// </summary>
public static class WindowKeys
{
    public static string FlightPlanWindow(Guid windowId) => $"{Extension.MailboxName}.flight-plan-window.{windowId:N}";
}
