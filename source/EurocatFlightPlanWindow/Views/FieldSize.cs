using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using VatSysExtensions;

namespace EurocatFlightPlanWindow.Views;

/// <summary>
/// Sizes a field from the number of characters and lines of the vatSys font that it holds. The size includes the
/// bevel and the padding of the field.
/// </summary>
/// <remarks>
/// These are attached properties, and not markup extensions, because the XAML designer does not apply the markup
/// extensions of this project: the fields would shrink to their text in the preview.
/// </remarks>
/// <example>
/// <code>
/// &lt;TextBox local:FieldSize.Characters="4" /&gt;
/// &lt;TextBox local:FieldSize.Lines="3" /&gt;
/// &lt;TextBox local:FieldSize.Characters="{Binding Characters}" /&gt;
/// </code>
/// </example>
public static class FieldSize
{
    // The bevel (2) and the padding (2) on each side, and 2 pixels so that the last character is not against the bevel
    const double HorizontalFrame = 2 * (2 + 2) + 2;

    // The bevel (2) and the padding (2) at the top and at the bottom
    const double VerticalFrame = 2 * (2 + 2);

    /// <summary>
    /// The number of characters that the field holds. Sets the width of the field. 0 does not set it.
    /// </summary>
    public static readonly DependencyProperty CharactersProperty = DependencyProperty.RegisterAttached(
        "Characters",
        typeof(int),
        typeof(FieldSize),
        new PropertyMetadata(0, OnCharactersChanged));

    /// <summary>
    /// The number of lines that a multi-line field shows. Sets the height of the field. 0 does not set it.
    /// </summary>
    /// <remarks>
    /// The template of the vatSys text box does not size the field from <c>MinLines</c>, thus use this property.
    /// </remarks>
    public static readonly DependencyProperty LinesProperty = DependencyProperty.RegisterAttached(
        "Lines",
        typeof(int),
        typeof(FieldSize),
        new PropertyMetadata(0, OnLinesChanged));

    public static int GetCharacters(DependencyObject element) => (int)element.GetValue(CharactersProperty);

    public static void SetCharacters(DependencyObject element, int value) => element.SetValue(CharactersProperty, value);

    public static int GetLines(DependencyObject element) => (int)element.GetValue(LinesProperty);

    public static void SetLines(DependencyObject element, int value) => element.SetValue(LinesProperty, value);

    /// <summary>
    /// The width of a field that holds <paramref name="count"/> characters.
    /// </summary>
    public static double Width(int count) => count * FontMetrics.CharacterWidth + HorizontalFrame;

    /// <summary>
    /// The height of a field that shows <paramref name="count"/> lines.
    /// </summary>
    public static double Height(int count) => count * FontMetrics.LineHeight + VerticalFrame;

    static void OnCharactersChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is FrameworkElement field)
        {
            if (e.NewValue is int and > 0)
                field.Width = Width((int)e.NewValue);
            else
                field.ClearValue(FrameworkElement.WidthProperty);
        }
    }

    static void OnLinesChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is FrameworkElement field)
        {
            if (e.NewValue is int and > 0)
                field.Height = Height((int)e.NewValue);
            else
                field.ClearValue(FrameworkElement.HeightProperty);
        }
    }
}

/// <summary>
/// The size of a character and of a line of the vatSys font, for <see cref="FieldSize"/>.
/// </summary>
/// <remarks>
/// A XAML designer can fail to load <see cref="VatSysFont"/> (from VatSysExtensions.Wpf). Then the fields would have no
/// width or height, and shrink to their text. Thus, if the measurement fails, use the size of the vatSys font
/// (Terminus, 16, bold) as it was measured.
/// </remarks>
internal static class FontMetrics
{
    const double FallbackCharacterWidth = 8;
    const double FallbackLineHeight = 18;

    static readonly Lazy<double> CharacterWidthValue = new(() => Measure(MeasureCharacter, FallbackCharacterWidth));
    static readonly Lazy<double> LineHeightValue = new(() => Measure(MeasureLine, FallbackLineHeight));

    public static double CharacterWidth => CharacterWidthValue.Value;
    public static double LineHeight => LineHeightValue.Value;

    // The measurements are in their own methods, so that a failure to load VatSysFont happens inside the try block
    static double Measure(Func<double> measure, double fallback)
    {
        try
        {
            var value = measure();
            return value > 0 ? value : fallback;
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    // The vatSys font is monospaced. If it is not, the widest character gives a field that holds all the characters.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static double MeasureCharacter()
    {
        var typeface = new Typeface(VatSysFont.Family, FontStyles.Normal, VatSysFont.Weight, FontStretches.Normal);
        var text = new FormattedText(
            "W",
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            VatSysFont.Size,
            Brushes.Black,
            pixelsPerDip: 1);

        return Math.Ceiling(text.WidthIncludingTrailingWhitespace);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static double MeasureLine() => Math.Ceiling(VatSysFont.Family.LineSpacing * VatSysFont.Size);
}
