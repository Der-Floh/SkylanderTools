using Avalonia.Platform.Storage;

using SkylanderTools.Common.Avalonia.Service.StorageServ;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Chooses a folder like a user would.</summary>
public sealed class FakeStorageService : IStorageService
{
    /// <summary>The folder to choose, or <see langword="null"/> to cancel.</summary>
    public string? PickedFolder { get; set; }

    public Task<string?> PickFolderAsync(string title) => Task.FromResult(PickedFolder);

    public Task<IReadOnlyList<IStorageFile>> PickFilesAsync(FilePickerOpenOptions options) => throw new NotSupportedException();

    public Task<IStorageFile?> PickSaveFileAsync(FilePickerSaveOptions options) => throw new NotSupportedException();

    public Task<IStorageFile?> GetFileAsync(string path) => throw new NotSupportedException();

    public Task<string> GetDownloadsFolderAsync() => throw new NotSupportedException();
}
