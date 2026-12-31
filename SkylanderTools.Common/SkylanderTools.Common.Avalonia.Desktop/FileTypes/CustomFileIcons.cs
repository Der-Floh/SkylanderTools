using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Sets the icons of single files, like a user can do in the file manager. GNOME and Cinnamon only let programs from system folders make
/// pictures of files, which an AppImage isn't.</summary>
[SupportedOSPlatform("linux")]
internal sealed class CustomFileIcons(
    AppInfo app, FigurePictures pictures, UserFolders folders, IFileTypeService fileType, ISystemTools tools, ILogger<CustomFileIcons> logger) : IFileIconService
{
    private const int IconSize = 256;
    private const string AttributeTool = "gio";
    private const string IconAttribute = "metadata::custom-icon";
    private const string DesktopVariable = "XDG_CURRENT_DESKTOP";

    private readonly Lock _updating = new();
    private readonly string _iconFolder = Path.Combine(folders.Data, app.PackageName, "icons");

    /// <summary>Whether the user works with a desktop that needs this.</summary>
    public static bool AreNeeded
        => Environment.GetEnvironmentVariable(DesktopVariable) is { } desktop
            && (desktop.Contains("GNOME", StringComparison.OrdinalIgnoreCase) || desktop.Contains("Cinnamon", StringComparison.OrdinalIgnoreCase));

    // An app that opens the files itself only touches them while it is registered for them.
    private bool IsWanted => !app.OpensFiles || fileType.IsRegistered;

    public Task ShowAsync(string path) => IsWanted ? Task.Run(() => Show(path)) : Task.CompletedTask;

    private void Show(string path)
    {
        try
        {
            lock (_updating)
            {
                var folder = Path.GetDirectoryName(path)!;
                var icons = ReadIcons(folder);
                ShowFigure(path, icons.GetValueOrDefault(Path.GetFileName(path)));
                foreach (var neighbor in Directory.EnumerateFiles(folder, $"*{SkyFile.FileExtension}").Where(file => file != path && !icons.ContainsKey(Path.GetFileName(file))))
                    ShowFigure(neighbor, currentIcon: null);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The figure files beside {File} could not get their pictures", path);
        }
    }

    private Dictionary<string, string> ReadIcons(string folder)
        => (tools.Run(AttributeTool, "list", "-a", IconAttribute, folder) ?? string.Empty)
            .Split('\n')
            .Select(line => line.Split($"\t{IconAttribute}=", 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(parts => parts[0].Split('\t')[0], parts => parts[1]);

    private void ShowFigure(string path, string? currentIcon)
    {
        if (Identify(path) is not { } figure)
            return;

        var iconPath = Path.Combine(_iconFolder, $"{figure.Id}_{figure.VariantId}.png");
        var icon = new Uri(iconPath).AbsoluteUri;
        if (currentIcon == icon || (currentIcon is not null && !IsOwnIcon(currentIcon)))
            return;

        if (!File.Exists(iconPath))
            Draw(figure, iconPath);
        if (tools.Run(AttributeTool, "set", path, IconAttribute, icon) is not null)
            NotifyFileManager(path);
    }

    private bool IsOwnIcon(string icon) => icon.StartsWith(new Uri(_iconFolder).AbsoluteUri, StringComparison.Ordinal);

    private SkyObjectEntry? Identify(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return pictures.Identify(file);
    }

    // An open window only looks at a file again when something about it changes, and setting the same permissions counts as that.
    private static void NotifyFileManager(string path) => File.SetUnixFileMode(path, File.GetUnixFileMode(path));

    // Both apps can run at once, so an icon only gets its name once it is complete.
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
