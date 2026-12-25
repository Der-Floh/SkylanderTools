using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Puts a label on the top edge of the outlined field it holds, as Material 3 shows it, for any field: text, number,
/// date or dropdown. The label has the background of the surface around the field, so that it cuts the outline.</summary>
public sealed class LabeledField : ContentControl
{
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<LabeledField, string?>(nameof(Label));

    public static readonly StyledProperty<IBrush?> LabelBackgroundProperty = AvaloniaProperty.Register<LabeledField, IBrush?>(nameof(LabelBackground));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public IBrush? LabelBackground
    {
        get => GetValue(LabelBackgroundProperty);
        set => SetValue(LabelBackgroundProperty, value);
    }
}
