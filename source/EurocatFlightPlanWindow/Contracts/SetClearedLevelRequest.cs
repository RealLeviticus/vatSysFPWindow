using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after CFL: Sets the cleared level.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. Send the request on the UI thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="Level">
/// The level that the controller typed, in the format of the vatSys CFL menu (for example, <c>090</c> or <c>A090B110</c>).
/// </param>
public record SetClearedLevelRequest(Guid WindowId, string Callsign, string Level) : IRequest, IFlightPlanWindowRequest;
