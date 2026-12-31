using Avalonia.Platform.Storage;

namespace SkylanderTools.Common.Avalonia.Service.StorageServ;

/// <summary>Opens file pickers and resolves files without depending on a window directly.</summary>
public interface IStorageService
{
    /// <summary>Shows an open-file picker.</summary>
    /// <param name="options">The picker configuration.</param>
    /// <returns>The selected files, or none if the user cancelled.</returns>
    Task<IReadOnlyList<IStorageFile>> PickFilesAsync(FilePickerOpenOptions options);

    /// <summary>Shows a save-file picker.</summary>
    /// <param name="options">The picker configuration.</param>
    /// <returns>The chosen file, or <see langword="null"/> if the user cancelled.</returns>
    Task<IStorageFile?> PickSaveFileAsync(FilePickerSaveOptions options);

    /// <summary>Shows a folder picker.</summary>
    /// <param name="title">The title of the picker.</param>
    /// <returns>The absolute path of the chosen folder, or <see langword="null"/> if the user cancelled.</returns>
    /// <exception cref="NotSupportedException">The folder isn't on this computer.</exception>
    Task<string?> PickFolderAsync(string title);

    /// <summary>Resolves a file from its path.</summary>
    /// <param name="path">The absolute or relative path.</param>
    /// <returns>The file, or <see langword="null"/> if it doesn't exist.</returns>
    Task<IStorageFile?> GetFileAsync(string path);

    /// <summary>Finds the user's downloads folder.</summary>
    /// <returns>The absolute path of the folder.</returns>
    Task<string> GetDownloadsFolderAsync();
}
