using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Service.FocusServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Desktop.Focus;

/// <inheritdoc cref="IWindowFocusService"/>
internal sealed class WindowFocusService(ITopLevelProvider topLevels, IDesktopWindows windows) : IWindowFocusService
{
    private bool _isTaken;
    private nint _previousWindow;

    public event EventHandler? Lost;

    public bool HasFocus => Window.IsActive;

    private Window Window => (Window)topLevels.GetTopLevel();

    public void Take()
    {
        Window.Deactivated -= OnDeactivated;
        Window.Deactivated += OnDeactivated;
        if (HasFocus)
            return;

        _isTaken = true;
        _previousWindow = windows.GetActive();
        if (Window.WindowState == WindowState.Minimized)
            Window.WindowState = WindowState.Normal;
        windows.Activate(Window.TryGetPlatformHandle()!.Handle);
    }

    public void Return()
    {
        if (!_isTaken || !HasFocus)
            return;

        // The desktop then gives the focus to the window that was used before. On Linux, those of Wayland can't be told apart.
        if (_previousWindow == 0)
            Window.WindowState = WindowState.Minimized;
        else
            windows.Activate(_previousWindow);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        Window.Deactivated -= OnDeactivated;
        _isTaken = false;
        Lost?.Invoke(this, EventArgs.Empty);
    }
}
