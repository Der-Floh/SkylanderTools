using Avalonia.Platform.Storage;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <summary>Opens file pickers and resolves files without depending on a window directly.</summary>
public interface IStorageService
{
    /// <summary>Shows an open-file picker for a single file.</summary>
    /// <param name="options">The picker configuration.</param>
    /// <returns>The selected file, or <see langword="null"/> if the user cancelled.</returns>
    Task<IStorageFile?> PickFileAsync(FilePickerOpenOptions options);

    /// <summary>Shows a save-file picker.</summary>
    /// <param name="options">The picker configuration.</param>
    /// <returns>The chosen file, or <see langword="null"/> if the user cancelled.</returns>
    Task<IStorageFile?> PickSaveFileAsync(FilePickerSaveOptions options);

    /// <summary>Resolves a file from its path.</summary>
    /// <param name="path">The absolute or relative path.</param>
    /// <returns>The file, or <see langword="null"/> if it doesn't exist.</returns>
    Task<IStorageFile?> GetFileAsync(string path);

    /// <summary>Finds the user's downloads folder.</summary>
    /// <returns>The absolute path of the folder.</returns>
    Task<string> GetDownloadsFolderAsync();
}
