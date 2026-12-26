using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views.Interop;

namespace SkylanderTools.Common.Avalonia.Views;

/// <summary>The window of an app. It opens where it was closed, and on Windows the app bar takes the place of its title bar.</summary>
public abstract class AppWindow : Window
{
    private const string TitleBarClass = "title-bar";
    private const double SystemTitleBarHeight = 40;

    private readonly ISettingsService _settings;
    private WindowPlacement? _normalPlacement;

    /// <param name="settings">Settings that are loaded already.</param>
    protected AppWindow(ISettingsService settings)
    {
        _settings = settings;
        ExtendClientAreaToDecorationsHint = OperatingSystem.IsWindows();
    }

    protected override Type StyleKeyOverride => typeof(Window);

    /// <summary>Puts the window back to its last place, and never makes it larger than the screen. Call this once its default size is set.</summary>
    protected void RestorePlacement()
    {
        if (_settings.Current.Window is { RememberPlacement: true, Placement: { } placement }
            && placement.Width >= MinWidth && placement.Height >= MinHeight)
            Restore(placement);

        FitIntoScreen();
    }

    private void Restore(WindowPlacement placement)
    {
        Width = placement.Width;
        Height = placement.Height;
        var position = new PixelPoint(placement.X, placement.Y);
        if (Screens.ScreenFromPoint(position) is not null)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = position;
        }
        if (placement.IsMaximized)
            WindowState = WindowState.Maximized;
    }

    // Laptops with a large scale factor have less room than the default size needs, and the title bar has to stay in reach.
    private void FitIntoScreen()
    {
        var screen = WindowStartupLocation == WindowStartupLocation.Manual ? Screens.ScreenFromPoint(Position) : Screens.Primary;
        if (screen is null)
            return;

        var room = screen.WorkingArea.Size.ToSize(screen.Scaling);
        var titleBarHeight = ExtendClientAreaToDecorationsHint ? 0 : SystemTitleBarHeight;
        Width = Math.Clamp(Width, MinWidth, Math.Max(MinWidth, room.Width));
        Height = Math.Clamp(Height, MinHeight, Math.Max(MinHeight, room.Height - titleBarHeight));
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        RememberNormalPlacement();
        PositionChanged += OnPositionChanged;
        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Attach(this);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        var placement = _settings.Current.Window.RememberPlacement && _normalPlacement is not null
            ? _normalPlacement with { IsMaximized = WindowState == WindowState.Maximized }
            : null;
        if (placement != _settings.Current.Window.Placement)
            _settings.Change(settings => settings.Window.Placement = placement);
    }

    protected override void OnClosed(EventArgs e)
    {
        PositionChanged -= OnPositionChanged;
        if (OperatingSystem.IsWindows())
            CaptionButtonHandCursor.Detach(this);
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty || change.Property == WindowStateProperty)
            RememberNormalPlacementSoon();
        else if (change.Property == IsExtendedIntoWindowDecorationsProperty)
            Classes.Set(TitleBarClass, IsExtendedIntoWindowDecorations);
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs e) => RememberNormalPlacementSoon();

    // Maximizing reports the new size and position before the new state.
    private void RememberNormalPlacementSoon() => Dispatcher.UIThread.Post(RememberNormalPlacement, DispatcherPriority.Background);

    private void RememberNormalPlacement()
    {
        if (WindowState == WindowState.Normal && IsVisible)
            _normalPlacement = new WindowPlacement { X = Position.X, Y = Position.Y, Width = ClientSize.Width, Height = ClientSize.Height };
    }
}
