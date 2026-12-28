using System.Globalization;
using System.Windows.Data;

namespace EurocatFlightPlanWindow.Views;

/// <summary>
/// <c>true</c> if the value is equal to the parameter. A function button binds its pressed look to the active mode of
/// the window with it, for example <c>IsChecked="{Binding ActiveMode, Converter=..., ConverterParameter=Hold}"</c>.
/// </summary>
public class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null && parameter is not null &&
        string.Equals(value.ToString(), parameter.ToString(), StringComparison.Ordinal);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
