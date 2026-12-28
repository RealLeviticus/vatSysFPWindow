using vatsys;

namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// The window shows the flight plan, and stops editing. The handlers send this message after a function finds,
/// creates, or changes a flight plan.
/// </summary>
/// <param name="WindowId">The window that shows the flight plan.</param>
/// <param name="Fdr">The flight plan, or <c>null</c> to clear the window. The ACID field does not change.</param>
public record ShowFlightPlanMessage(Guid WindowId, FDP2.FDR? Fdr);
