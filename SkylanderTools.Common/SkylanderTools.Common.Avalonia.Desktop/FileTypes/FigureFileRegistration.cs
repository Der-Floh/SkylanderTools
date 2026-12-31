using System.Runtime.Versioning;

using Microsoft.Win32;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>The entries about .sky files in the registry, as Microsoft describes them for apps that open files. They belong to the user, except for the library
/// where Explorer would ignore it then.</summary>
[SupportedOSPlatform("windows")]
internal sealed class FigureFileRegistration
{
    // The library for Explorer has the first two ids inside. The third one is what Windows calls a handler for thumbnails.
    private const string FigureIconsId = "{1449EC28-A393-4CA0-A432-1849FB651A8D}";
    private const string FigureThumbnailsId = "{0EAC1DC1-255E-4B2A-9A35-9EDFBF082A80}";
    private const string ThumbnailHandler = "{E357FCCD-A995-4576-B01F-234630154E96}";
    private const string IconHandler = "IconHandler";

    private const string Classes = @"Software\Classes";
    private const string SharedAssociations = $@"{Classes}\SystemFileAssociations";
    private const string AppList = @"Software\RegisteredApplications";
    private const string IconFromHandler = "%1";
    private const string TypeOfChosenProgram = @"Applications\";
    private const string TypeDescription = "Skylanders figure";

    private readonly AppInfo _app;
    private readonly IWindowsShell _shell;
    private readonly RegistryKey _user;
    private readonly RegistryKey _libraries;
    private readonly string _typeKey;
    private readonly string _extensionKey;
    private readonly string _handlersKey;
    private readonly string _appKey;

    public FigureFileRegistration(AppInfo app, IWindowsShell shell, RegistryKey user, RegistryKey machine)
    {
        _app = app;
        _shell = shell;
        _user = user;
        _libraries = shell.IgnoresLibrariesOfUser ? machine : user;
        TypeName = app.PackageName + SkyFile.FileExtension;
        _typeKey = $@"{Classes}\{TypeName}";
        _extensionKey = $@"{Classes}\{SkyFile.FileExtension}";
        _handlersKey = $@"{SharedAssociations}\{SkyFile.FileExtension}\shellex";
        _appKey = $@"Software\{app.PackageName}";
    }

    /// <summary>What the registry calls the type of the files.</summary>
    public string TypeName { get; }

    /// <summary>The program that opens the files. It may be gone by now.</summary>
    public string? ProgramPath => Read(_user, CommandKey)?.Split('"') is [_, var path, ..] ? path : null;

    /// <summary>The library that Explorer asks for the icon of a file.</summary>
    public string? LibraryPath => Read(_libraries, LibraryKey(FigureIconsId));

    private string CommandKey => $@"{_typeKey}\shell\open\command";

    private string OpenWithKey => $@"{_extensionKey}\OpenWithProgids";

    private string CapabilitiesKey => $@"{_appKey}\Capabilities";

    /// <summary>Writes all entries that are missing or outdated.</summary>
    /// <param name="programPath">The program that opens the files.</param>
    /// <param name="iconPath">The icon for files without a library.</param>
    /// <param name="libraryPath">The library for Explorer, if there is one.</param>
    /// <param name="replacesOtherApp">Whether to take the place of another app that has registered itself for the files.</param>
    /// <returns>Whether there were any.</returns>
    public bool Write(string programPath, string iconPath, string? libraryPath, bool replacesOtherApp)
    {
        List<Entry> entries = [.. DescribeType(programPath, libraryPath is null ? iconPath : IconFromHandler)];
        if (replacesOtherApp || !IsTakenByOtherApp)
            entries.Add(new(_extensionKey, null, TypeName));
        if (libraryPath is null)
            return Set(_user, entries);

        entries.AddRange(DescribeHandlers());
        return Set(_libraries, DescribeLibrary(programPath, libraryPath)) | Set(_user, entries);
    }

    public void Remove()
    {
        if (Read(_user, _extensionKey) == TypeName)
            DeleteValue(_extensionKey, string.Empty);
        DeleteValue(OpenWithKey, TypeName);
        DeleteValue(AppList, _app.PackageName);

        foreach (var key in new[] { _typeKey, _appKey, $@"{_handlersKey}\{IconHandler}", $@"{_handlersKey}\{ThumbnailHandler}" })
            _user.DeleteSubKeyTree(key, throwOnMissingSubKey: false);
        foreach (var id in new[] { FigureIconsId, FigureThumbnailsId })
            _libraries.DeleteSubKeyTree(HandlerKey(id), throwOnMissingSubKey: false);
        foreach (var key in new[] { OpenWithKey, _extensionKey, _handlersKey, $@"{SharedAssociations}\{SkyFile.FileExtension}", SharedAssociations })
            DeleteIfEmpty(key);
    }

    private IEnumerable<Entry> DescribeType(string programPath, string iconPath) =>
    [
        new(_typeKey, null, TypeDescription),
        new($@"{_typeKey}\DefaultIcon", null, iconPath),
        new(CommandKey, null, $"\"{programPath}\" \"%1\""),
        new(OpenWithKey, TypeName, string.Empty),
        new(CapabilitiesKey, "ApplicationName", _app.Name),
        new(CapabilitiesKey, "ApplicationDescription", $"Opens {SkyFile.FileExtension} files."),
        new($@"{CapabilitiesKey}\FileAssociations", SkyFile.FileExtension, TypeName),
        new(AppList, _app.PackageName, CapabilitiesKey),
    ];

    // The handlers belong to the extension instead of the type, so files that the user opens in another app show their figures as well. Figures have a
    // frame of their own, so thumbnails need neither the one that Windows can draw (Treatment) nor the icon of the app in a corner (TypeOverlay).
    private IEnumerable<Entry> DescribeHandlers() =>
    [
        new($@"{_handlersKey}\{IconHandler}", null, FigureIconsId),
        new($@"{_handlersKey}\{ThumbnailHandler}", null, FigureThumbnailsId),
        new(_typeKey, "Treatment", 0),
        new(_typeKey, "TypeOverlay", string.Empty),
    ];

    private static IEnumerable<Entry> DescribeLibrary(string programPath, string libraryPath) =>
    [
        .. DescribeHandler(FigureIconsId, libraryPath),
        .. DescribeHandler(FigureThumbnailsId, libraryPath),
        new(HandlerKey(FigureThumbnailsId), "Editor", programPath),
    ];

    private static IEnumerable<Entry> DescribeHandler(string id, string libraryPath) =>
    [
        new(HandlerKey(id), null, TypeDescription),
        new(LibraryKey(id), null, libraryPath),
        new(LibraryKey(id), "ThreadingModel", "Apartment"),
    ];

    // A program that the user has picked for the files is none that has registered itself for them, and Windows prefers it either way.
    private bool IsTakenByOtherApp
        => _shell.FindFileType(SkyFile.FileExtension) is { } type && type != TypeName && !type.StartsWith(TypeOfChosenProgram, StringComparison.OrdinalIgnoreCase);

    private static string HandlerKey(string id) => $@"{Classes}\CLSID\{id}";

    private static string LibraryKey(string id) => $@"{HandlerKey(id)}\InprocServer32";

    private static string? Read(RegistryKey root, string key)
    {
        using var entry = root.OpenSubKey(key);
        return entry?.GetValue(null) as string;
    }

    private static bool Set(RegistryKey root, IEnumerable<Entry> entries)
    {
        var hasChanged = false;
        foreach (var entry in entries)
        {
            using var key = root.CreateSubKey(entry.Key);
            if (entry.Value.Equals(key.GetValue(entry.Name)))
                continue;

            key.SetValue(entry.Name, entry.Value);
            hasChanged = true;
        }
        return hasChanged;
    }

    private void DeleteValue(string key, string name)
    {
        using var entry = _user.OpenSubKey(key, writable: true);
        entry?.DeleteValue(name, throwOnMissingValue: false);
    }

    private void DeleteIfEmpty(string key)
    {
        using (var entry = _user.OpenSubKey(key))
        {
            if (entry is null or { SubKeyCount: > 0 } or { ValueCount: > 0 })
                return;
        }
        _user.DeleteSubKey(key, throwOnMissingSubKey: false);
    }

    /// <param name="Key">The key in the part of the registry that belongs to the user or to all of them.</param>
    /// <param name="Name">The name of the value, or <see langword="null"/> for the default one.</param>
    /// <param name="Value">What the value should be.</param>
    private sealed record Entry(string Key, string? Name, object Value);
}
