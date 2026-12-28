namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// A request from a Flight Plan Window.
/// </summary>
/// <remarks>
/// If the handler throws an exception, the window shows the error in its message area (see
/// <see cref="Behaviours.FlightPlanWindowErrorBehaviour{TRequest,TResponse}"/>). The handler can also send messages to
/// the window with its <see cref="WindowId"/> (see <see cref="Messages"/>).
/// </remarks>
public interface IFlightPlanWindowRequest
{
    /// <summary>
    /// The window that sent the request.
    /// </summary>
    Guid WindowId { get; }
}
