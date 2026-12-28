using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// A function button of the Flight Plan Window, for the flight plan that the window shows.
/// </summary>
/// <remarks>
/// Each function has its own request type, and its own handler in <see cref="Handlers"/>. To add a function, add a
/// request that inherits from this record, a handler for it, and a command in the view model that sends it.
/// <para>
/// Send the requests on the UI thread, because the handlers change the flight plans and open the vatSys menus. The
/// handlers do not wait for anything, so they run on the thread that sends the request.
/// </para>
/// </remarks>
/// <param name="WindowId">The window that sent the request.</param>
/// <param name="Callsign">The callsign of the flight plan.</param>
public abstract record FlightPlanFunctionRequest(Guid WindowId, string Callsign) : IRequest, IFlightPlanWindowRequest;
