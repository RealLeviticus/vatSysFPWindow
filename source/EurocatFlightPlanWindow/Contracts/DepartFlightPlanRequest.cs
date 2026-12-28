using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after DEP: Activates the flight plan manually, with the ATD that the controller typed.
/// </summary>
/// <remarks>
/// An empty ATD departs the flight plan now. CDEP (<see cref="CancelDepartureRequest"/>) cancels the departure. The handler
/// sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. Send the request on the UI thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="ActualDepartureTime">The ATD that the controller typed (HHmm), or an empty string.</param>
public record DepartFlightPlanRequest(Guid WindowId, string Callsign, string ActualDepartureTime)
    : IRequest, IFlightPlanWindowRequest;
