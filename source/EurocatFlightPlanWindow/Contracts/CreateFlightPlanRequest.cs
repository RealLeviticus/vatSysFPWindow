using EurocatFlightPlanWindow.FlightPlans;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER while the window creates a flight plan: Creates the flight plan from the fields, and tells the network.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window with the new flight plan. Send the
/// request on the UI thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Fields">The fields of the window. ACID is the callsign of the new flight plan.</param>
public record CreateFlightPlanRequest(Guid WindowId, FlightPlanFieldValues Fields)
    : IRequest, IFlightPlanWindowRequest;
