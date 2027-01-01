using Avalonia.Platform.Storage;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <inheritdoc cref="IStorageService"/>
/// <summary>Creates the service on top of the app's root view.</summary>
/// <param name="topLevelProvider">Provides the root view that gives access to the platform's storage.</param>
public sealed class StorageService(ITopLevelProvider topLevelProvider) : IStorageService
{
    private const string DownloadsFolderName = "Downloads";

    private IStorageProvider StorageProvider => topLevelProvider.GetTopLevel().StorageProvider;

    /// <inheritdoc/>
    public Task<IReadOnlyList<IStorageFile>> PickFilesAsync(FilePickerOpenOptions options)
        => StorageProvider.CanOpen
            ? StorageProvider.OpenFilePickerAsync(options)
            : throw new NotSupportedException("Opening files isn't supported in this environment.");

    /// <inheritdoc/>
    public Task<IStorageFile?> PickSaveFileAsync(FilePickerSaveOptions options)
        => StorageProvider.CanSave
            ? StorageProvider.SaveFilePickerAsync(options)
            : throw new NotSupportedException("Saving files isn't supported in this environment.");

    /// <inheritdoc/>
    public async Task<string?> PickFolderAsync(string title)
    {
        if (!StorageProvider.CanPickFolder)
            throw new NotSupportedException("Choosing a folder isn't supported in this environment.");

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return folders.Count == 0
            ? null
            : folders[0].TryGetLocalPath() ?? throw new NotSupportedException($"{folders[0].Name} can't be used, because it isn't a folder of this computer.");
    }

    /// <inheritdoc/>
    public Task<IStorageFile?> GetFileAsync(string path)
        => StorageProvider.TryGetFileFromPathAsync(Path.GetFullPath(path));

    /// <inheritdoc/>
    public async Task<string> GetDownloadsFolderAsync()
    {
        var folder = await StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Downloads);
        return folder?.TryGetLocalPath()
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DownloadsFolderName);
    }
}
