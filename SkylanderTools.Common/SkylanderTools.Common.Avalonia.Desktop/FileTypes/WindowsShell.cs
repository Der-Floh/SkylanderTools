using System.Runtime.InteropServices;
using System.Runtime.Versioning;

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
}
