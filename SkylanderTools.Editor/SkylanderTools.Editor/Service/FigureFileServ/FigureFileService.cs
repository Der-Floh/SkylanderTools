using Avalonia.Platform.Storage;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Editor.Service.FigureFileServ;

/// <inheritdoc cref="IFigureFileService"/>
/// <summary>Creates the service on top of the platform's storage.</summary>
/// <param name="storageService">Opens pickers and resolves paths.</param>
/// <param name="fileIconService">Lets the files show their figures.</param>
/// <param name="serializer">Tells which figure is in a file.</param>
/// <param name="logger">Records why a file couldn't be written.</param>
public sealed class FigureFileService(
    IStorageService storageService,
    IFileIconService fileIconService,
    ISkyFileSerializer serializer,
    ILogger<FigureFileService> logger) : IFigureFileService
{
    private const string DefaultExtension = ".sky";
    private static readonly string[] Extensions = [DefaultExtension, ".ske", ".skd", ".dmp"];

    private static readonly FilePickerFileType FigureFileType = new("Skylander Files")
    {
        Patterns = [.. Extensions.Select(extension => $"*{extension}")],
    };

    /// <inheritdoc/>
    public bool IsFigureFile(string fileName)
        => Extensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<FigureFile>> PickAsync(bool allowMultiple)
    {
        var files = await storageService.PickFilesAsync(new FilePickerOpenOptions
        {
            Title = "Pick Skylander File",
            AllowMultiple = allowMultiple,
            FileTypeFilter = [FigureFileType, FilePickerFileTypes.All],
            SuggestedFileType = FigureFileType,
        });
        return await Task.WhenAll(files.Select(ReadAsync));
    }

    /// <inheritdoc/>
    public async Task<FigureFile> ReadAsync(string path)
    {
        var file = await storageService.GetFileAsync(path)
            ?? throw new FileNotFoundException($"File not found: {path}", path);
        return await ReadAsync(file);
    }

    /// <inheritdoc/>
    public async Task<FigureFile> ReadAsync(IStorageFile file)
    {
        using var stream = await file.OpenReadAsync();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        var dump = buffer.ToArray();
        return new FigureFile(dump, ShowFigure(dump, new FigureLocation(file.Name, file.TryGetLocalPath(), file)));
    }

    /// <inheritdoc/>
    public async Task<FigureLocation?> SaveAsync(byte[] dump, FigureLocation? location, string suggestedName)
    {
        if (location?.LocalPath is { } path)
        {
            await File.WriteAllBytesAsync(path, dump);
            return ShowFigure(dump, location);
        }

        if (location?.File is { } file && await TryWriteAsync(file, dump))
            return location;

        var fileName = GetFileName(location, suggestedName);
        return OperatingSystem.IsBrowser()
            ? await SaveToPickedFileAsync(dump, "Save Skylander File", fileName)
            : await SaveToDownloadsAsync(dump, fileName);
    }

    /// <inheritdoc/>
    public Task<FigureLocation?> ExportAsync(byte[] dump, FigureLocation? location, string suggestedName)
        => SaveToPickedFileAsync(dump, "Export Skylander File", GetFileName(location, suggestedName));

    private async Task<FigureLocation?> SaveToPickedFileAsync(byte[] dump, string title, string fileName)
    {
        var file = await storageService.PickSaveFileAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = fileName,
            DefaultExtension = DefaultExtension,
            FileTypeChoices = [FigureFileType],
        });
        if (file is null)
            return null;

        await WriteAsync(file, dump);
        return ShowFigure(dump, new FigureLocation(file.Name, file.TryGetLocalPath(), file));
    }

    private async Task<FigureLocation?> SaveToDownloadsAsync(byte[] dump, string fileName)
    {
        var folder = await storageService.GetDownloadsFolderAsync();
        Directory.CreateDirectory(folder);

        var path = FindFreePath(folder, fileName);
        await File.WriteAllBytesAsync(path, dump);
        return ShowFigure(dump, new FigureLocation(Path.GetFileName(path), path, File: null));
    }

    private FigureLocation ShowFigure(byte[] dump, FigureLocation location)
    {
        if (location.LocalPath is { } path && dump.Length == SkyFile.FileSize && serializer.Identify(dump) is { } figure)
            fileIconService.Show(path, figure);
        return location;
    }

    // The browser may refuse to write to a file that the user only allowed to be read.
    private async Task<bool> TryWriteAsync(IStorageFile file, byte[] dump)
    {
        try
        {
            await WriteAsync(file, dump);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not write back to {FileName}", file.Name);
            return false;
        }
    }

    private static async Task WriteAsync(IStorageFile file, byte[] dump)
    {
        var stream = await file.OpenWriteAsync();
        try
        {
            await stream.WriteAsync(dump, 0, dump.Length);
        }
        finally
        {
            // Browsers only store the content once the stream is disposed asynchronously.
            await stream.DisposeAsync();
        }
    }

    private static string FindFreePath(string folder, string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        var path = Path.Combine(folder, fileName);
        for (var suffix = 2; File.Exists(path); suffix++)
            path = Path.Combine(folder, $"{name} ({suffix}){extension}");
        return path;
    }

    private static string GetFileName(FigureLocation? location, string suggestedName) => location?.Name ?? Sanitize(suggestedName) + DefaultExtension;

    private static string Sanitize(string name)
        => string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
}
