using System.Reflection;
using System.Runtime.InteropServices;

namespace SkylanderTools.Common.Portal.LibUsb;

/// <summary>
/// On .NET Framework, LibUsbDotNet's bare <c>DllImport("libusb-1.0")</c> fails to resolve even with
/// libusb-1.0.dll next to the exe (its smart resolver is compiled out for netstandard2.0). Preloading
/// a copy saved under the exact bare name fixes it - see
/// https://github.com/LibUsbDotNet/LibUsbDotNet/issues/183. No-op elsewhere.
/// </summary>
internal static class LibUsbNativeBootstrap
{
    private const string ResourceName = "native-libusb-1.0.dll";
    private const uint LoadWithAlteredSearchPath = 0x00000008;

    private static readonly object SyncRoot = new();
    private static bool _initialized;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, uint dwFlags);

    /// <summary>Must be called before the first use of any LibUsbDotNet type.</summary>
    internal static void Initialize()
    {
        if (_initialized || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return;

        lock (SyncRoot)
        {
            if (_initialized)
                return;

            var extractedPath = ExtractToBareNamedFile();
            if (LoadLibraryEx(extractedPath, IntPtr.Zero, LoadWithAlteredSearchPath) == IntPtr.Zero)
            {
                var error = Marshal.GetLastWin32Error();
                throw new PortalIOException($"Failed to preload the embedded libusb-1.0 library (Win32 error {error}).");
            }

            _initialized = true;
        }
    }

    private static string ExtractToBareNamedFile()
    {
        var assembly = typeof(LibUsbNativeBootstrap).Assembly;
        var version = assembly.GetName().Version?.ToString() ?? "0";
        var nativeDirectory = Path.Combine(Path.GetTempPath(), "SkylanderTools", "native", version);
        Directory.CreateDirectory(nativeDirectory);

        // Bare name (no extension) - must match LibUsbDotNet's DllImport("libusb-1.0") exactly.
        var extractedPath = Path.Combine(nativeDirectory, "libusb-1.0");

        using var resourceStream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new PortalIOException($"Embedded resource '{ResourceName}' was not found.");

        // Reuse an existing extraction only when its size matches, so a truncated file left by a
        // crashed run isn't trusted.
        if (File.Exists(extractedPath) && new FileInfo(extractedPath).Length == resourceStream.Length)
            return extractedPath;

        // Write to a unique temp file then move into place, so a partial write never appears at the
        // final path and a concurrent process's copy is used if it wins the move.
        var tempPath = extractedPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            resourceStream.CopyTo(fileStream);
        }

        try
        {
            if (File.Exists(extractedPath))
                File.Delete(extractedPath);
            File.Move(tempPath, extractedPath);
        }
        catch (IOException)
        {
            // Another process already extracted/loaded it - drop our temp and use theirs.
            try { File.Delete(tempPath); } catch { /* best effort */ }
        }

        return extractedPath;
    }
}
