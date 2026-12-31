using Avalonia;
using Avalonia.Controls;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The bar at the bottom: a short text, or what the buttons of a controller do while one is in use.</summary>
public sealed partial class StatusBarView : UserControl
{
    public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty.Register<StatusBarView, string?>(nameof(Text));

    public static readonly StyledProperty<string?> VersionProperty = AvaloniaProperty.Register<StatusBarView, string?>(nameof(Version));

    public static readonly StyledProperty<IReadOnlyList<KeyHint>?> HintsProperty = AvaloniaProperty.Register<StatusBarView, IReadOnlyList<KeyHint>?>(nameof(Hints));

    public static readonly StyledProperty<bool> IsControllerInUseProperty = AvaloniaProperty.Register<StatusBarView, bool>(nameof(IsControllerInUse));

    public StatusBarView() => InitializeComponent();

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The version of the app.</summary>
    public string? Version
    {
        get => GetValue(VersionProperty);
        set => SetValue(VersionProperty, value);
    }

    /// <summary>What the buttons of the controller do.</summary>
    public IReadOnlyList<KeyHint>? Hints
    {
        get => GetValue(HintsProperty);
        set => SetValue(HintsProperty, value);
    }

    public bool IsControllerInUse
    {
        get => GetValue(IsControllerInUseProperty);
        set => SetValue(IsControllerInUseProperty, value);
    }
}
