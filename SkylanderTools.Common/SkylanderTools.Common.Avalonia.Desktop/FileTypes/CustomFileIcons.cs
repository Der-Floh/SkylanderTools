using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Sets the icon of single files, like a user can do in the file manager. GNOME and Cinnamon only let programs from system folders make
/// pictures of files, which an AppImage isn't.</summary>
internal sealed class CustomFileIcons(
    AppInfo app, FigurePictures pictures, UserFolders folders, IFileTypeService fileType, ISystemTools tools, ILogger<CustomFileIcons> logger) : IFileIconService
{
    private const int IconSize = 256;
    private const string AttributeTool = "gio";
    private const string IconAttribute = "metadata::custom-icon";
    private const string DesktopVariable = "XDG_CURRENT_DESKTOP";

    private readonly string _iconFolder = Path.Combine(folders.Data, app.PackageName, "icons");
    private readonly ConcurrentDictionary<string, string> _icons = new();

    /// <summary>Whether the user works with a desktop that needs this.</summary>
    public static bool AreNeeded
        => Environment.GetEnvironmentVariable(DesktopVariable) is { } desktop
            && (desktop.Contains("GNOME", StringComparison.OrdinalIgnoreCase) || desktop.Contains("Cinnamon", StringComparison.OrdinalIgnoreCase));

    public void Show(string path, SkyObjectEntry figure)
    {
        var iconPath = Path.Combine(_iconFolder, $"{figure.Id}_{figure.VariantId}.png");
        if (IsWanted && pictures.Contains(figure) && _icons.GetValueOrDefault(path) != iconPath)
            _ = Task.Run(() => SetIcon(path, figure, iconPath));
    }

    // An app that opens the files itself only touches them while it is registered for them.
    private bool IsWanted => !app.OpensFiles || fileType.IsRegistered;

    private void SetIcon(string path, SkyObjectEntry figure, string iconPath)
    {
        try
        {
            if (!File.Exists(iconPath))
                Draw(figure, iconPath);
            if (tools.Run(AttributeTool, "set", path, IconAttribute, new Uri(iconPath).AbsoluteUri) is not null)
                _icons[path] = iconPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "{File} could not get its picture", path);
        }
    }

    // Two files can ask for the same icon at once.
    private void Draw(SkyObjectEntry figure, string iconPath)
    {
        Directory.CreateDirectory(_iconFolder);
        var partialPath = Path.Combine(_iconFolder, Path.GetRandomFileName());
        using (var picture = pictures.Draw(figure, IconSize))
        using (var file = File.Create(partialPath))
            picture.Encode(file, SKEncodedImageFormat.Png, quality: 100);
        File.Move(partialPath, iconPath, overwrite: true);
    }
}
