using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace SkylanderTools.Common.Avalonia.Desktop.Focus;

/// <summary>Talks to the window manager of a Linux desktop, as freedesktop.org describes it. Under Wayland it only knows the windows of X11 apps.</summary>
[SupportedOSPlatform("linux")]
internal sealed partial class X11DesktopWindows : IDesktopWindows
{
    private const string X11 = "libX11.so.6";
    private const string ActiveWindowName = "_NET_ACTIVE_WINDOW";
    private const nint WindowType = 33;
    private const int ClientMessage = 33;
    private const int LongFormat = 32;
    private const nint SubstructureMask = (1 << 19) | (1 << 20);

    // Window managers may refuse a program that asks for itself, but not one that acts for the user.
    private const nint FromUser = 2;

    public nint GetActive() => UseDisplay((display, root, activeWindow) =>
    {
        if (XGetWindowProperty(display, root, activeWindow, 0, 1, delete: 0, WindowType, out _, out _, out var count, out _, out var value) != 0 || value == 0)
            return 0;

        var window = count == 0 ? 0 : Marshal.ReadIntPtr(value);
        _ = XFree(value);
        return window;
    });

    public void Activate(nint window) => UseDisplay((display, root, activeWindow) =>
    {
        var message = new ClientMessageEvent
        {
            Type = ClientMessage,
            Window = window,
            MessageType = activeWindow,
            Format = LongFormat,
            Source = FromUser,
        };
        return XSendEvent(display, root, propagate: 0, SubstructureMask, message);
    });

    private static nint UseDisplay(Func<nint, nint, nint, nint> use)
    {
        var display = XOpenDisplay(0);
        if (display == 0)
            return 0;

        try
        {
            return use(display, XDefaultRootWindow(display), XInternAtom(display, ActiveWindowName, onlyIfExists: 0));
        }
        finally
        {
            _ = XCloseDisplay(display);
        }
    }

    [LibraryImport(X11)]
    private static partial nint XOpenDisplay(nint name);

    [LibraryImport(X11)]
    private static partial int XCloseDisplay(nint display);

    [LibraryImport(X11)]
    private static partial nint XDefaultRootWindow(nint display);

    [LibraryImport(X11, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint XInternAtom(nint display, string name, int onlyIfExists);

    [LibraryImport(X11)]
    private static partial int XGetWindowProperty(nint display, nint window, nint property, nint offset, nint length, int delete, nint type,
        out nint actualType, out int actualFormat, out nint count, out nint remainingBytes, out nint value);

    [LibraryImport(X11)]
    private static partial int XFree(nint data);

    [LibraryImport(X11)]
    private static partial int XSendEvent(nint display, nint window, int propagate, nint eventMask, in ClientMessageEvent message);

    /// <summary>XClientMessageEvent, as large as every XEvent has to be.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 24 * 8)]
    private struct ClientMessageEvent
    {
        public int Type;
        public nint Serial;
        public int IsSent;
        public nint Display;
        public nint Window;
        public nint MessageType;
        public int Format;
        public nint Source;
        public nint Timestamp;
        public nint CurrentWindow;
    }
}
