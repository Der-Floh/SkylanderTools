using Avalonia.Platform.Storage;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <inheritdoc cref="IStorageService"/>
public sealed class StorageService : IStorageService
{
    /// <inheritdoc/>
    public IStorageProvider StorageProvider => field ??= _topLevelProvider.GetTopLevel().StorageProvider;

    /// <inheritdoc/>
    public bool CanOpenFiles => StorageProvider.CanOpen;

    /// <inheritdoc/>
    public bool CanOpenFolders => StorageProvider.CanPickFolder;

    /// <inheritdoc/>
    public bool CanSaveFiles => StorageProvider.CanSave;

    private readonly ITopLevelProvider _topLevelProvider;
    private readonly ILogger<StorageService> _logger;

    /// <summary>Creates the service resolving pickers through <paramref name="topLevelProvider"/>.</summary>
    public StorageService(ITopLevelProvider topLevelProvider, ILogger<StorageService> logger)
    {
        _topLevelProvider = topLevelProvider;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IStorageFile>> OpenFilePickerAsync(FilePickerOpenOptions options)
    {
        _logger.LogDebug("Opening file picker: title={Title}", options.Title);
        var result = await StorageProvider.OpenFilePickerAsync(options);
        _logger.LogDebug("File picker returned {Count} file(s)", result.Count);
        return result;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IStorageFolder>> OpenFolderPickerAsync(FolderPickerOpenOptions options)
    {
        _logger.LogDebug("Opening folder picker: title={Title}", options.Title);
        var result = await StorageProvider.OpenFolderPickerAsync(options);
        _logger.LogDebug("Folder picker returned {Count} folder(s)", result.Count);
        return result;
    }

    /// <inheritdoc/>
    public async Task<IStorageFile?> SaveFilePickerAsync(FilePickerSaveOptions options)
    {
        _logger.LogDebug("Opening save file picker: title={Title}", options.Title);
        var result = await StorageProvider.SaveFilePickerAsync(options);
        _logger.LogDebug("Save file picker returned: {FileName}", result?.Name);
        return result;
    }

    /// <inheritdoc/>
    public Task<IStorageFile?> TryGetFileFromPathAsync(string absolutePath)
        => StorageProvider.TryGetFileFromPathAsync(new Uri(absolutePath));
}
