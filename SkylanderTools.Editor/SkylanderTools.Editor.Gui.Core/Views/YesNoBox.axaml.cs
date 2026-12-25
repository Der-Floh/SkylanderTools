using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>A reusable yes/no dropdown for boolean fields, so they can sit in an <see cref="InfoRow"/>
/// alongside the other dropdown-based editors instead of using a bare checkbox.</summary>
public sealed partial class YesNoBox : UserControl
{
    /// <summary>The bound boolean value.</summary>
    public static readonly StyledProperty<bool> ValueProperty =
        AvaloniaProperty.Register<YesNoBox, bool>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Gets or sets the bound boolean value.</summary>
    public bool Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Creates the control.</summary>
    public YesNoBox()
    {
        InitializeComponent();
    }
}
