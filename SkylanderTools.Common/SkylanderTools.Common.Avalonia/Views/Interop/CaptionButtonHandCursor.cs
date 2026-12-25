using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Views.Interop;

/// <summary>Shows the hand cursor over the minimize, maximize and close buttons that the app draws. Windows counts them as part
/// of the window frame, so it picks their cursor itself instead of asking the app.</summary>
[SupportedOSPlatform("windows")]
internal static partial class CaptionButtonHandCursor
{
    private const uint WmSetCursor = 0x0020;
    private const int HtMinButton = 8;
    private const int HtMaxButton = 9;
    private const int HtClose = 20;
    private const int IdcHand = 32649;

    private static readonly Win32Properties.CustomWndProcHookCallback Hook = OnWindowMessage;
    private static readonly nint HandCursor = LoadCursor(0, IdcHand);

    public static void Attach(TopLevel topLevel) => Win32Properties.AddWndProcHookCallback(topLevel, Hook);

    public static void Detach(TopLevel topLevel) => Win32Properties.RemoveWndProcHookCallback(topLevel, Hook);

    private static nint OnWindowMessage(nint window, uint message, nint wParam, nint lParam, ref bool handled)
    {
        var hitTest = (short)(lParam & 0xFFFF);
        if (message != WmSetCursor || hitTest is not (HtMinButton or HtMaxButton or HtClose))
            return 0;

        SetCursor(HandCursor);
        handled = true;
        return 1;
    }

    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static partial nint LoadCursor(nint instance, nint cursorName);

    [LibraryImport("user32.dll")]
    private static partial nint SetCursor(nint cursor);
}
