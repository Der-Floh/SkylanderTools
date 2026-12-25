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
    public async Task<IStorageFile?> PickFileAsync(FilePickerOpenOptions options)
    {
        if (!StorageProvider.CanOpen)
            throw new NotSupportedException("Opening files isn't supported in this environment.");

        options.AllowMultiple = false;
        var files = await StorageProvider.OpenFilePickerAsync(options);
        return files.FirstOrDefault();
    }

    /// <inheritdoc/>
    public Task<IStorageFile?> PickSaveFileAsync(FilePickerSaveOptions options)
        => StorageProvider.CanSave
            ? StorageProvider.SaveFilePickerAsync(options)
            : throw new NotSupportedException("Saving files isn't supported in this environment.");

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
