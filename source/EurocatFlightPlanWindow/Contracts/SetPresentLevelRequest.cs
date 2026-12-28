using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// ENTER after PRL: Sets the last level that the pilot reported.
/// </summary>
/// <remarks>
/// The handler sends <see cref="Messages.ShowFlightPlanMessage"/> to the window. Send the request on the UI thread.
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
/// <param name="Level">The level that the controller typed, in the format of vatSys (for example, <c>090</c>).</param>
public record SetPresentLevelRequest(Guid WindowId, string Callsign, string Level) : IRequest, IFlightPlanWindowRequest;
