using System.Globalization;

using Avalonia.Data;
using Avalonia.Data.Converters;

namespace SkylanderTools.Editor.Converters;

/// <summary>Bridges an integer-typed model value and a <see cref="decimal"/>-based numeric editor.</summary>
public sealed class NumericToDecimalConverter : IValueConverter
{
    public static NumericToDecimalConverter Instance { get; } = new();

    /// <summary>Converts the bound numeric value to <see cref="decimal"/> for the editor.</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is null ? null : System.Convert.ToDecimal(value, CultureInfo.InvariantCulture);

    /// <summary>Converts the editor's <see cref="decimal"/> back to the model's numeric type. An empty editor
    /// leaves the model alone.</summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is null ? BindingOperations.DoNothing : System.Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
}
