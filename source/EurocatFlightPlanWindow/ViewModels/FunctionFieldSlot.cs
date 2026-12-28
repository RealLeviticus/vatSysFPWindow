namespace EurocatFlightPlanWindow.ViewModels;

/// <summary>
/// One of the seven places in the function fields row (H1 to H7): a label, and the field that the function edits.
/// </summary>
/// <param name="Label">The label (field a), or an empty string for a blank place.</param>
/// <param name="Field">The field (field b), or <c>null</c> for a blank place.</param>
/// <param name="Characters">The width of the field, in characters.</param>
public sealed record FunctionFieldSlot(string Label, FieldViewModel? Field, int Characters)
{
    /// <summary>
    /// The number of places in the row.
    /// </summary>
    public const int Count = 7;

    public static FunctionFieldSlot Blank { get; } = new("", null, 0);

    /// <summary>
    /// The places for the fields of a function, followed by blank places.
    /// </summary>
    public static IReadOnlyList<FunctionFieldSlot> Row(params FunctionFieldSlot[] slots) =>
        [..slots, ..Enumerable.Repeat(Blank, Count - slots.Length)];

    public static IReadOnlyList<FunctionFieldSlot> Empty { get; } = Row();
}
