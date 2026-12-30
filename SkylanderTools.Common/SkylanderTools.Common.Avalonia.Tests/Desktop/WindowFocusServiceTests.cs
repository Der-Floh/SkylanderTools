using System.Reflection;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using SkylanderTools.Common.Avalonia.Desktop.Focus;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop;

public sealed class WindowFocusServiceTests : IDisposable, IDesktopWindows
{
    private const nint Game = 77;

    private readonly Window _window = new();
    private readonly WindowFocusService _focus;
    private readonly nint _app;
    private nint _active = Game;
    private int _lostCount;

    public WindowFocusServiceTests()
    {
        var topLevels = new TopLevelProvider();
        topLevels.SetTopLevel(_window);
        _window.Show();
        _app = _window.TryGetPlatformHandle()!.Handle;
        _focus = new WindowFocusService(topLevels, this);
        _focus.Lost += (_, _) => _lostCount++;
        SetActive(false);
    }

    public void Dispose() => _window.Close();

    nint IDesktopWindows.GetActive() => _active;

    void IDesktopWindows.Activate(nint window)
    {
        _active = window;
        SetActive(window == _app);
    }

    [AvaloniaFact]
    public void TheFocus_GoesBackToTheWindowItWasTakenFrom()
    {
        _focus.Take();
        Assert.Equal((true, _app), (_focus.HasFocus, _active));

        _focus.Return();
        Assert.Equal((false, Game), (_focus.HasFocus, _active));
        Assert.Equal(1, _lostCount);
    }

    [AvaloniaFact]
    public void AMinimizedApp_ComesBack()
    {
        _window.WindowState = WindowState.Minimized;

        _focus.Take();

        Assert.Equal(WindowState.Normal, _window.WindowState);
        Assert.True(_focus.HasFocus);
    }

    [AvaloniaFact]
    public void WithoutAKnownWindow_TheAppGetsOutOfTheWay()
    {
        _active = 0;

        _focus.Take();
        _focus.Return();

        Assert.Equal(WindowState.Minimized, _window.WindowState);
    }

    [AvaloniaFact]
    public void AUserWhoWentElsewhere_IsNotSentBackToTheGame()
    {
        _focus.Take();
        SetActive(false);
        _active = 88;
        Assert.Equal(1, _lostCount);
        _focus.Return();

        SetActive(true);
        _focus.Take();
        _focus.Return();

        Assert.Equal((true, 88), (_focus.HasFocus, _active));
    }

    [AvaloniaFact]
    public void AnAppThatHadTheFocusAnyway_KeepsIt()
    {
        SetActive(true);

        _focus.Take();
        _focus.Return();

        Assert.Equal((true, Game, 0), (_focus.HasFocus, _active, _lostCount));
        Assert.Equal(WindowState.Normal, _window.WindowState);
    }

    // The headless windows never lose the focus on their own.
    private void SetActive(bool isActive)
    {
        var platformWindow = typeof(TopLevel).GetProperty("PlatformImpl", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.GetValue(_window)!;
        ((Action?)platformWindow.GetType().GetProperty(isActive ? "Activated" : "Deactivated")!.GetValue(platformWindow))?.Invoke();
    }
}
