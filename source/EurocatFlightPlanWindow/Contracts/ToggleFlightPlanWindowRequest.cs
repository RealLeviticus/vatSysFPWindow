using MediatR;

namespace EurocatFlightPlanWindow.Contracts;

/// <summary>
/// Selects the other Flight Plan Window: the window of this extension, or the vatSys window. The selection applies to
/// the next window that opens, and stays for the next time that vatSys starts.
/// </summary>
/// <remarks>
/// The request can be sent on any thread. The response is <c>true</c> if the window of this extension is now selected.
/// </remarks>
public record ToggleFlightPlanWindowRequest : IRequest<bool>;
