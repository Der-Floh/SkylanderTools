using Avalonia;
using Avalonia.Controls.Primitives;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A row that turns an option on or off, with an explanation below its label. A click anywhere on the row counts.</summary>
public sealed class SettingSwitch : ToggleButton
{
    public static readonly StyledProperty<string?> DescriptionProperty = AvaloniaProperty.Register<SettingSwitch, string?>(nameof(Description));

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
