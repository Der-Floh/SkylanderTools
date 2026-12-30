namespace SkylanderTools.Common.Avalonia.Desktop.Focus;

/// <summary>The windows of all programs on the desktop.</summary>
internal interface IDesktopWindows
{
    /// <summary>Gets the handle of the window that has the focus, or zero if it can't be told.</summary>
    nint GetActive();

    void Activate(nint window);
}
