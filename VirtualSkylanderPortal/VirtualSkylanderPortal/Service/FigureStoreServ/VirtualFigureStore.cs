using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Where the virtual portal keeps its figure files.</summary>
/// <param name="Folder">The absolute path of the folder.</param>
public sealed record VirtualFigureStoreOptions(string Folder)
{
    // On Windows, the setup installs into the app's folder in the local application data, and uninstalling deletes that.
    private static readonly Environment.SpecialFolder UserData =
        OperatingSystem.IsWindows() ? Environment.SpecialFolder.ApplicationData : Environment.SpecialFolder.LocalApplicationData;

    /// <summary>The folder in the user's application data.</summary>
    public static VirtualFigureStoreOptions Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(UserData, Environment.SpecialFolderOption.Create),
        "VirtualSkylanderPortal",
        "Figures"));
}

/// <inheritdoc cref="IVirtualFigureStore"/>
/// <summary>Creates the store.</summary>
/// <param name="options">Where the files are kept.</param>
/// <param name="factory">Creates brand-new figures.</param>
/// <param name="serializer">Turns figures into the bytes of a file and back.</param>
/// <param name="fileIcons">Lets the files show their figures.</param>
/// <param name="logger">Records every new file.</param>
public sealed class VirtualFigureStore(
    VirtualFigureStoreOptions options,
    ISkyFileFactory factory,
    ISkyFileSerializer serializer,
    IFileIconService fileIcons,
    ILogger<VirtualFigureStore> logger) : IVirtualFigureStore
{
    /// <inheritdoc/>
    public string GetOrCreateFile(SkyObjectEntry entry)
    {
        var path = GetPath(entry);
        if (!IsComplete(path))
            CreateFile(path, entry);
        _ = fileIcons.ShowAsync(path);
        return path;
    }

    /// <inheritdoc/>
    public SkyFile? Read(SkyObjectEntry entry)
    {
        var path = GetPath(entry);
        if (!IsComplete(path))
            return null;

        using var stream = LockedFile.OpenRead(path);
        return serializer.Deserialize(stream);
    }

    /// <inheritdoc/>
    public bool IsInUse(SkyObjectEntry entry)
    {
        var path = GetPath(entry);
        if (!File.Exists(path))
            return false;

        try
        {
            // Emulators save to the file, so they keep it open and don't let anyone else write to it.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }

    private void CreateFile(string path, SkyObjectEntry entry)
    {
        if (entry.Id is not { } id || entry.VariantNumber is not { } variant)
            throw new InvalidOperationException($"The catalog has no id for '{entry.DisplayName}', so no figure can be created.");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        WriteAtOnce(path, serializer.Serialize(factory.Create((ushort)id, variant)));
        logger.LogDebug("Created the figure file of {Name} at {Path}", entry.DisplayName, path);
    }

    private string GetPath(SkyObjectEntry entry) => Path.Combine(options.Folder, entry.SkyFilePath);

    private static bool IsComplete(string path)
        => new FileInfo(path) is { Exists: true, Length: SkyFile.FileSize };

    // A file that was cut off by a crash would be refused forever, so it only gets its name once it is complete.
    private static void WriteAtOnce(string path, byte[] dump)
    {
        var temporaryPath = path + ".tmp";
        File.WriteAllBytes(temporaryPath, dump);
        File.Delete(path);
        File.Move(temporaryPath, path);
    }
}
