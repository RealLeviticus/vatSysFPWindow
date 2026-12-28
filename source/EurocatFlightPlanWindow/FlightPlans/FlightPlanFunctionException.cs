namespace EurocatFlightPlanWindow.FlightPlans;

/// <summary>
/// A flight plan function cannot be done. The Flight Plan Window that asked for the function shows the message in its
/// message area (see <see cref="Behaviours.FlightPlanWindowErrorBehaviour{TRequest,TResponse}"/>).
/// </summary>
public class FlightPlanFunctionException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>
    /// The function is not available for the flight plan now, for example because the state changed after the window
    /// turned the button on.
    /// </summary>
    public static FlightPlanFunctionException NotAvailable(string function, string callsign) =>
        new($"'{callsign}' : {function} not available");
}
