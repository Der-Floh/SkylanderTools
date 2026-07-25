using System.Runtime.InteropServices;

namespace SkylanderTools.Common.Avalonia.Utilities;

/// <summary>Runtime platform checks shared across the Avalonia apps.</summary>
public static class PlatformInfo
{
    /// <summary>Whether the app is running as WebAssembly in a browser.</summary>
    public static bool IsBrowser { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Create("BROWSER"));
}
