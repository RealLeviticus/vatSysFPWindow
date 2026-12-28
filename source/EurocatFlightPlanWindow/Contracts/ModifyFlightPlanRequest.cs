using EurocatFlightPlanWindow.FlightPlans;
using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after MOD: Changes the flight plan to the fields, sets the ASSR and the OPDATA, and tells the network.
/// </summary>
/// <remarks>
/// The handler checks the ASSR before it changes the flight plan. Then it sends
/// <see cref="Messages.ShowFlightPlanMessage"/> to the window with the changed flight plan. Send the request on the UI
/// thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="Fields">The fields of the window.</param>
/// <param name="AssignedSsrCode">
/// The new ASSR in octal, an empty string to remove the ASSR, or <c>null</c> to keep the ASSR.
/// </param>
/// <param name="OpData">The new OPDATA, or <c>null</c> to keep the OPDATA.</param>
public record ModifyFlightPlanRequest(
    Guid WindowId,
    string Callsign,
    FlightPlanFieldValues Fields,
    string? AssignedSsrCode = null,
    string? OpData = null)
    : IRequest, IFlightPlanWindowRequest;
