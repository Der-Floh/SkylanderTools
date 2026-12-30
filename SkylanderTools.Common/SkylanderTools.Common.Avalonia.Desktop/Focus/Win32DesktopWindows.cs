using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SkylanderTools.Common.Avalonia.Desktop.Focus;

[SupportedOSPlatform("windows")]
internal sealed partial class Win32DesktopWindows : IDesktopWindows
{
    private const int Restore = 9;

    public nint GetActive() => GetForegroundWindow();

    public void Activate(nint window)
    {
        // Some games minimize themselves when they lose the focus in fullscreen.
        if (IsIconic(window))
            ShowWindow(window, Restore);

        // Windows only lets a program to the front that got or sent the last input, and a controller doesn't count as such. A mouse input
        // that does nothing is enough.
        _ = SendInput(1, new Input(), Marshal.SizeOf<Input>());
        SetForegroundWindow(window);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint window, int command);

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint count, in Input inputs, int size);

    /// <summary>INPUT of 64-bit Windows. All zeros are a mouse that doesn't move.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 40)]
    private readonly struct Input;
}
