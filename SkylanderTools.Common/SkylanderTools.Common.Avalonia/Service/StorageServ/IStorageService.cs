using Avalonia.Platform.Storage;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <summary>Wraps the active top-level's <see cref="IStorageProvider"/> so view models can open
/// file/folder pickers and resolve files without depending on a window directly.</summary>
public interface IStorageService
{
    /// <summary>The underlying Avalonia storage provider for the active top-level.</summary>
    IStorageProvider StorageProvider { get; }

    /// <summary>Whether the platform can show an open-file picker.</summary>
    bool CanOpenFiles { get; }

    /// <summary>Whether the platform can show an open-folder picker.</summary>
    bool CanOpenFolders { get; }

    /// <summary>Whether the platform can show a save-file picker.</summary>
    bool CanSaveFiles { get; }

    /// <summary>Shows an open-file picker and returns the selected files.</summary>
    /// <param name="options">The picker configuration.</param>
    Task<IReadOnlyList<IStorageFile>> OpenFilePickerAsync(FilePickerOpenOptions options);

    /// <summary>Shows an open-folder picker and returns the selected folders.</summary>
    /// <param name="options">The picker configuration.</param>
    Task<IReadOnlyList<IStorageFolder>> OpenFolderPickerAsync(FolderPickerOpenOptions options);

    /// <summary>Shows a save-file picker and returns the chosen file, or <see langword="null"/> if cancelled.</summary>
    /// <param name="options">The picker configuration.</param>
    Task<IStorageFile?> SaveFilePickerAsync(FilePickerSaveOptions options);

    /// <summary>Resolves a storage file from an absolute path, or <see langword="null"/> if unavailable.</summary>
    /// <param name="absolutePath">The absolute file-system path.</param>
    Task<IStorageFile?> TryGetFileFromPathAsync(string absolutePath);
}
