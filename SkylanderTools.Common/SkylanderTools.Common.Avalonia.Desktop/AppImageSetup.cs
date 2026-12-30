using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.SetupServ;

namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>Installs an AppImage for the current user, which needs no admin rights: it moves to the folder for programs and gets an entry in
/// the app menu.</summary>
internal sealed class AppImageSetup : IAppSetup
{
    private const string IconExtension = ".png";
    private const string PartialSuffix = ".partial";

    private readonly AppInfo _app;
    private readonly AppImage _appImage;
    private readonly ILogger<AppImageSetup> _logger;
    private readonly string _programPath;
    private readonly string _entryPath;
    private readonly string _iconPath;

    public AppImageSetup(AppInfo app, AppImage appImage, UserFolders folders, ILogger<AppImageSetup> logger)
    {
        _app = app;
        _appImage = appImage;
        _logger = logger;
        InstallFolder = folders.Programs;
        _programPath = Path.Combine(folders.Programs, app.PackageName + AppImage.Extension);
        _entryPath = Path.Combine(folders.Data, "applications", app.PackageName + DesktopEntry.Extension);
        _iconPath = Path.Combine(folders.Data, "icons", "hicolor", "256x256", "apps", app.PackageName + IconExtension);
    }

    public string InstallFolder { get; }

    public bool CanInstall => !IsInstalled && File.Exists(_appImage.Path) && !IsManagedByAnotherApp();

    public bool IsInstalled => _appImage.Path == _programPath && File.Exists(_programPath) && File.Exists(_entryPath);

    public void Install()
    {
        if (_appImage.Path != _programPath)
            MoveAppImage();

        CreateFolderOf(_iconPath);
        File.Copy(GetContentPath(IconExtension), _iconPath, overwrite: true);
        CreateFolderOf(_entryPath);
        File.WriteAllText(_entryPath, DesktopEntry.Create(File.ReadLines(GetContentPath(DesktopEntry.Extension)), _programPath, _iconPath, _app.OpensFiles));
        _logger.LogInformation("Installed {AppImage}", _programPath);
    }

    public void Uninstall()
    {
        foreach (var path in new[] { _entryPath, _iconPath, _programPath }.Where(File.Exists))
            File.Delete(path);
        _logger.LogInformation("Uninstalled {AppImage}", _programPath);
    }

    // Copied first, as the download can be on another drive or in a folder that can't be changed.
    private void MoveAppImage()
    {
        var partialPath = _programPath + PartialSuffix;
        CreateFolderOf(_programPath);
        File.Copy(_appImage.Path, partialPath, overwrite: true);
        File.Move(partialPath, _programPath, overwrite: true);
        DeleteDownload(_appImage.Path);
        _appImage.Path = _programPath;
    }

    private void DeleteDownload(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "{AppImage} is installed, but the download could not be deleted", path);
        }
    }

    // Tools like AppImageLauncher and Gear Lever have a folder and app menu entries of their own.
    private bool IsManagedByAnotherApp()
    {
        var folder = Path.GetDirectoryName(_entryPath)!;
        return Directory.Exists(folder)
            && Directory.EnumerateFiles(folder, $"*{DesktopEntry.Extension}").Where(path => path != _entryPath).Any(StartsAppImage);
    }

    private bool StartsAppImage(string entryPath)
    {
        try
        {
            return DesktopEntry.Starts(File.ReadLines(entryPath), _appImage.Path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogDebug(ex, "The app menu entry {Entry} can't be read", entryPath);
            return false;
        }
    }

    private string GetContentPath(string extension) => Path.Combine(_appImage.ContentFolder, _app.PackageName + extension);

    private static void CreateFolderOf(string path) => Directory.CreateDirectory(Path.GetDirectoryName(path)!);
}
