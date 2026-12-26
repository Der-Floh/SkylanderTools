using Avalonia;
using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Controls;

namespace SkylanderTools.Editor.Controls;

/// <summary>A value with an icon and a label, for values that can't be edited.</summary>
public sealed class Fact : ContentControl
{
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<Fact, string?>(nameof(Label));

    public static readonly StyledProperty<SvgIconSource?> IconProperty = AvaloniaProperty.Register<Fact, SvgIconSource?>(nameof(Icon));

    public static readonly StyledProperty<string?> SymbolProperty = AvaloniaProperty.Register<Fact, string?>(nameof(Symbol));

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public SvgIconSource? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>The path of a symbol to show instead of the icon.</summary>
    public string? Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }
}
