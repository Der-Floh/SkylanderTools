using Avalonia;
using Avalonia.Controls;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>
/// Lookless "icon + label + value" row used throughout <see cref="MainView"/>'s Character/Stats
/// columns. <see cref="ContentControl.Content"/> holds the arbitrary value control
/// (TextBlock/TextBox/ComboBox/NumericUpDown/...) — set it as the element's implicit child content,
/// same as any other ContentControl. Rows that need a read-only/editable swap instead set
/// <see cref="DisplayContent"/> and <see cref="EditContent"/>, and bind <see cref="IsEditing"/> to
/// pick which one shows.
/// </summary>
public sealed class InfoRow : ContentControl
{
    /// <summary>Identifies the <see cref="Icon"/> styled property.</summary>
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<InfoRow, string?>(nameof(Icon));

    /// <summary>Identifies the <see cref="Label"/> styled property.</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<InfoRow, string?>(nameof(Label));

    /// <summary>Identifies the <see cref="DisplayContent"/> styled property.</summary>
    public static readonly StyledProperty<object?> DisplayContentProperty =
        AvaloniaProperty.Register<InfoRow, object?>(nameof(DisplayContent));

    /// <summary>Identifies the <see cref="EditContent"/> styled property.</summary>
    public static readonly StyledProperty<object?> EditContentProperty =
        AvaloniaProperty.Register<InfoRow, object?>(nameof(EditContent));

    /// <summary>Identifies the <see cref="IsEditing"/> styled property.</summary>
    public static readonly StyledProperty<bool> IsEditingProperty =
        AvaloniaProperty.Register<InfoRow, bool>(nameof(IsEditing));

    /// <summary>Identifies the <see cref="IconIsRaw"/> styled property.</summary>
    public static readonly StyledProperty<bool> IconIsRawProperty =
        AvaloniaProperty.Register<InfoRow, bool>(nameof(IconIsRaw));

    /// <summary>The row's icon asset path (SVG).</summary>
    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>The row's label text.</summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Read-only content shown while <see cref="IsEditing"/> is false.</summary>
    public object? DisplayContent
    {
        get => GetValue(DisplayContentProperty);
        set => SetValue(DisplayContentProperty, value);
    }

    /// <summary>Editable content shown while <see cref="IsEditing"/> is true.</summary>
    public object? EditContent
    {
        get => GetValue(EditContentProperty);
        set => SetValue(EditContentProperty, value);
    }

    /// <summary>Whether the row shows its editable content instead of the read-only content.</summary>
    public bool IsEditing
    {
        get => GetValue(IsEditingProperty);
        set => SetValue(IsEditingProperty, value);
    }

    /// <summary>
    /// True for icons showing actual figure data (e.g. the Element badge) rather than decorative
    /// UI iconography — excludes the icon from the app-wide enabled/disabled Svg CSS recoloring
    /// (see <c>Svg:not(.raw)</c> in Accents/Styles.axaml), so its own colors are never overridden.
    /// </summary>
    public bool IconIsRaw
    {
        get => GetValue(IconIsRawProperty);
        set => SetValue(IconIsRawProperty, value);
    }
}
