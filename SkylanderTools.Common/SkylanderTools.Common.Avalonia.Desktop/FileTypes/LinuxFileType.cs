using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.SetupServ;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Registers an installed AppImage for .sky files in the way that freedesktop.org describes, which all desktops follow.</summary>
internal sealed class LinuxFileType : IFileTypeService
{
    public const string TypeName = "application/x-skylanders-figure";

    // The name of the type with a dash. Named as generic icon as well, or GNOME prefers the generic icon of its own theme.
    private const string IconName = "application-x-skylanders-figure";

    private const string TypeDatabaseTool = "update-mime-database";
    private const string EntryDatabaseTool = "update-desktop-database";
    private const string DefaultAppTool = "xdg-mime";
    private const string IconResource = "figure-file.png";

    private const string TypeDescription =
        $"""
        <?xml version="1.0" encoding="UTF-8"?>
        <mime-info xmlns="http://www.freedesktop.org/standards/shared-mime-info">
          <mime-type type="{TypeName}">
            <comment>Skylanders figure</comment>
            <generic-icon name="{IconName}"/>
            <glob pattern="*{SkyFile.FileExtension}"/>
          </mime-type>
        </mime-info>

        """;

    private readonly IAppSetup _setup;
    private readonly AppImage _appImage;
    private readonly ISystemTools _tools;
    private readonly ILogger<LinuxFileType> _logger;
    private readonly string _typesFolder;
    private readonly string _entriesFolder;
    private readonly string _entryPath;
    private readonly string _typePath;
    private readonly string _thumbnailerPath;
    private readonly string _iconPath;

    public LinuxFileType(AppInfo app, IAppSetup setup, AppImage appImage, UserFolders folders, ISystemTools tools, ILogger<LinuxFileType> logger)
    {
        _setup = setup;
        _appImage = appImage;
        _tools = tools;
        _logger = logger;
        _typesFolder = Path.Combine(folders.Data, "mime");
        _entriesFolder = Path.Combine(folders.Data, "applications");
        _entryPath = Path.Combine(_entriesFolder, app.PackageName + DesktopEntry.Extension);
        _typePath = Path.Combine(_typesFolder, "packages", app.PackageName + ".xml");
        _thumbnailerPath = Path.Combine(folders.Data, "thumbnailers", app.PackageName + ".thumbnailer");
        _iconPath = Path.Combine(folders.Data, "icons", "hicolor", "256x256", "mimetypes", IconName + ".png");
    }

    public bool IsSupported => _setup.IsInstalled;

    public bool IsAutomatic => true;

    public bool IsRegistered => File.Exists(_typePath);

    public bool IsOtherAppChosen
        => _tools.Run(DefaultAppTool, "query", "default", TypeName) is { Length: > 0 } entry && entry != Path.GetFileName(_entryPath);

    public string? SystemSettingsUrl => null;

    public void Register(bool replacesOtherApp = false)
    {
        bool[] changes =
        [
            Write(_typePath, TypeDescription),
            Write(_thumbnailerPath, DescribeThumbnailer()),
            Write(_entryPath, DesktopEntry.SetFileType(File.ReadLines(_entryPath), TypeName)),
            WriteIcon(),
        ];
        if (changes.Contains(true))
            RefreshDatabases();
        if (replacesOtherApp && IsOtherAppChosen)
            _tools.Run(DefaultAppTool, "default", Path.GetFileName(_entryPath), TypeName);
    }

    public void Unregister()
    {
        foreach (var path in new[] { _typePath, _thumbnailerPath, _iconPath }.Where(File.Exists))
            File.Delete(path);
        if (File.Exists(_entryPath))
            Write(_entryPath, DesktopEntry.SetFileType(File.ReadLines(_entryPath), fileType: null));
        RefreshDatabases();
    }

    private string DescribeThumbnailer() => string.Join('\n',
        "[Thumbnailer Entry]",
        $"TryExec={DesktopEntry.Escape(_appImage.Path)}",
        $"Exec={DesktopEntry.Quote(_appImage.Path)} {PictureCommand.Option} %i %o %s",
        $"MimeType={TypeName};",
        string.Empty);

    private void RefreshDatabases()
    {
        if (_tools.Run(TypeDatabaseTool, _typesFolder) is null || _tools.Run(EntryDatabaseTool, _entriesFolder) is null)
            _logger.LogWarning("The desktop may only know .sky files after the next login");
    }

    private bool WriteIcon()
    {
        if (File.Exists(_iconPath))
            return false;

        CreateFolderOf(_iconPath);
        using var icon = typeof(LinuxFileType).Assembly.GetManifestResourceStream(IconResource)!;
        using var file = File.Create(_iconPath);
        icon.CopyTo(file);
        return true;
    }

    private static bool Write(string path, string content)
    {
        if (File.Exists(path) && File.ReadAllText(path) == content)
            return false;

        CreateFolderOf(path);
        File.WriteAllText(path, content);
        return true;
    }

    private static void CreateFolderOf(string path) => Directory.CreateDirectory(Path.GetDirectoryName(path)!);
}
