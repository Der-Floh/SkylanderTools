using Avalonia.Platform.Storage;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <inheritdoc cref="IStorageService"/>
/// <summary>Creates the service resolving pickers through <paramref name="topLevelProvider"/>.</summary>
public sealed class StorageService(ITopLevelProvider topLevelProvider, ILogger<StorageService> logger) : IStorageService
{
    /// <inheritdoc/>
    public IStorageProvider StorageProvider => field ??= topLevelProvider.GetTopLevel().StorageProvider;

    /// <inheritdoc/>
    public bool CanOpenFiles => StorageProvider.CanOpen;

    /// <inheritdoc/>
    public bool CanOpenFolders => StorageProvider.CanPickFolder;

    /// <inheritdoc/>
    public bool CanSaveFiles => StorageProvider.CanSave;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IStorageFile>> OpenFilePickerAsync(FilePickerOpenOptions options)
    {
        logger.LogDebug("Opening file picker: title={Title}", options.Title);
        var result = await StorageProvider.OpenFilePickerAsync(options);
        logger.LogDebug("File picker returned {Count} file(s)", result.Count);
        return result;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IStorageFolder>> OpenFolderPickerAsync(FolderPickerOpenOptions options)
    {
        logger.LogDebug("Opening folder picker: title={Title}", options.Title);
        var result = await StorageProvider.OpenFolderPickerAsync(options);
        logger.LogDebug("Folder picker returned {Count} folder(s)", result.Count);
        return result;
    }

    /// <inheritdoc/>
    public async Task<IStorageFile?> SaveFilePickerAsync(FilePickerSaveOptions options)
    {
        logger.LogDebug("Opening save file picker: title={Title}", options.Title);
        var result = await StorageProvider.SaveFilePickerAsync(options);
        logger.LogDebug("Save file picker returned: {FileName}", result?.Name);
        return result;
    }

    /// <inheritdoc/>
    public Task<IStorageFile?> TryGetFileFromPathAsync(string absolutePath)
        => StorageProvider.TryGetFileFromPathAsync(new Uri(absolutePath));
}
