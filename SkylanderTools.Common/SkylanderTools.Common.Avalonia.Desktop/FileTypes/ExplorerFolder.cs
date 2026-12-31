using Microsoft.Extensions.Logging;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>The folder with everything that Windows Explorer loads for .sky files. Explorer keeps using a library that it has loaded once, and the
/// icons beside it, so each version of the app has a folder of its own.</summary>
internal sealed class ExplorerFolder(ExplorerSetup setup, ILogger<ExplorerFolder> logger)
{
    public string Location => setup.Folder;

    public string IconPath => Path.Combine(Location, FigureIcons.GeneralIcon);

    /// <summary>The library for Explorer, or <see langword="null"/> if the app came without one.</summary>
    public string? LibraryPath => File.Exists(setup.LibraryPath) ? Path.Combine(Location, LibraryName) : null;

    private string LibraryName => Path.GetFileName(setup.LibraryPath);

    private string AllVersions => Path.GetDirectoryName(Location)!;

    /// <summary>Creates the folder with the library and the general icon.</summary>
    public void Prepare()
    {
        Directory.CreateDirectory(Location);
        if (!File.Exists(IconPath))
            FigureIcons.WriteGeneralIcon(Location);
        if (LibraryPath is { } library && !HasSameContent(setup.LibraryPath, library))
        {
            Discard(library);
            File.Copy(setup.LibraryPath, library);
        }
    }

    /// <summary>Deletes the folders of other versions, except for those that Explorer still uses.</summary>
    public void DeleteOtherVersions()
    {
        foreach (var folder in Directory.GetDirectories(AllVersions).Where(folder => folder != Location))
        {
            try
            {
                File.Delete(Path.Combine(folder, LibraryName));
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogDebug(ex, "{Folder} is still in use", folder);
            }
        }
    }

    /// <summary>Deletes the folders of all versions, even if Explorer still uses them.</summary>
    public void Delete()
    {
        if (!Directory.Exists(AllVersions))
            return;

        foreach (var library in Directory.GetFiles(AllVersions, LibraryName, SearchOption.AllDirectories))
            Discard(library);
        Directory.Delete(AllVersions, recursive: true);
    }

    private static bool HasSameContent(string path, string otherPath)
        => File.Exists(otherPath) && File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(otherPath));

    // Windows doesn't delete a library while a program uses it, but lets it move.
    private static void Discard(string library)
    {
        try
        {
            File.Delete(library);
        }
        catch (UnauthorizedAccessException)
        {
            File.Move(library, Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        }
    }
}
