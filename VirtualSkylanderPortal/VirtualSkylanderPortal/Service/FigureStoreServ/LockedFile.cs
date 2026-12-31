using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Win32.SafeHandles;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Opens files that another program keeps open and writes to.</summary>
internal static partial class LockedFile
{
    private const int ReadOnly = 0;
    private const int CloseOnExec = 0x80000;

    /// <summary>Opens a file to read it, without getting in the way of the program that writes to it.</summary>
    /// <exception cref="IOException">The file can't be opened.</exception>
    public static FileStream OpenRead(string path)
        => OperatingSystem.IsLinux()
            ? OpenWithoutLock(path)
            : new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    // On Linux, .NET locks every file that it opens by its path, which fails while an emulator has a lock on it.
    [SupportedOSPlatform("linux")]
    private static FileStream OpenWithoutLock(string path)
    {
        var handle = Open(path, ReadOnly | CloseOnExec);
        return handle.IsInvalid
            ? throw new IOException($"{Marshal.GetLastPInvokeErrorMessage()}: {path}")
            : new FileStream(handle, FileAccess.Read);
    }

    [LibraryImport("libc", EntryPoint = "open", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial SafeFileHandle Open(string path, int flags);
}
