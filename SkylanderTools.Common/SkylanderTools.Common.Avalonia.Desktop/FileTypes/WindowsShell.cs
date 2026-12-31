using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Principal;

using Microsoft.Win32.SafeHandles;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <inheritdoc cref="IWindowsShell"/>
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsShell : IWindowsShell
{
    private const int Success = 0;
    private const int LongestTypeName = 256;
    private const uint IgnoreUnknownTypes = 0x400;
    private const int RegisteredName = 20;
    private const int FileTypesChanged = 0x08000000;
    private const uint DeliverAtOnce = 0x3000;
    private const int ElevationType = 18;
    private const int NotSplitByUserAccountControl = 1;

    public bool IgnoresLibrariesOfUser
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent(TokenAccessLevels.Query);
            return Environment.IsPrivilegedProcess
                && GetTokenInformation(identity.AccessToken, ElevationType, out var type, sizeof(int), out _)
                && type == NotSplitByUserAccountControl;
        }
    }

    public string? FindFileType(string extension)
    {
        var name = new char[LongestTypeName];
        var length = (uint)name.Length;
        return AssocQueryString(IgnoreUnknownTypes, RegisteredName, extension, null, name, ref length) == Success ? new string(name, 0, (int)length - 1) : null;
    }

    public void NotifyFileTypesChanged() => SHChangeNotify(FileTypesChanged, DeliverAtOnce, 0, 0);

    [LibraryImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int AssocQueryString(uint flags, int wanted, string extension, string? verb, [Out] char[] result, ref uint length);

    [LibraryImport("shell32.dll")]
    private static partial void SHChangeNotify(int change, uint flags, nint firstItem, nint secondItem);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetTokenInformation(SafeAccessTokenHandle token, int kind, out int value, int size, out int length);
}
