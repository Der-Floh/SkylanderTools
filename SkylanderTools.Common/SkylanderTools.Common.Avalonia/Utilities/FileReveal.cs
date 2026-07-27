using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SkylanderTools.Common.Avalonia.Utilities;

/// <summary>Opens the OS file manager focused on a saved file, per platform.</summary>
public static class FileReveal
{
    /// <summary>Opens the platform file manager with <paramref name="path"/> selected (or its folder on Linux).</summary>
    /// <param name="path">The absolute path to reveal.</param>
    public static void RevealInFileManager(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            Process.Start("explorer.exe", $"/select,\"{path}\"")?.Dispose();
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            Process.Start("open", $"-R \"{path}\"")?.Dispose();
        }
        else
        {
            // xdg-open can't select a file, so open its containing directory instead.
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Process.Start("xdg-open", $"\"{directory}\"")?.Dispose();
        }
    }
}
