using Avalonia.Platform.Storage;

namespace SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;

/// <summary>Opens and saves figure files, on disk as well as in the browser.</summary>
public interface IFigureFileService
{
    /// <summary>Whether <paramref name="fileName"/> has the extension of a figure file.</summary>
    bool IsFigureFile(string fileName);

    /// <summary>Lets the user pick a figure file and reads it.</summary>
    /// <returns>The file, or <see langword="null"/> if the user cancelled.</returns>
    Task<FigureFile?> PickAsync();

    /// <summary>Reads a figure file by its path.</summary>
    /// <param name="path">The absolute or relative path.</param>
    /// <exception cref="FileNotFoundException">The file doesn't exist.</exception>
    Task<FigureFile> ReadAsync(string path);

    /// <summary>Reads a figure file.</summary>
    /// <param name="file">The platform's handle to the file.</param>
    Task<FigureFile> ReadAsync(IStorageFile file);

    /// <summary>Writes a figure back to where it came from. Without a location it becomes a new file: in the
    /// downloads folder, or at a place the user picks in the browser.</summary>
    /// <param name="dump">The bytes to write.</param>
    /// <param name="location">Where the figure came from, if from a file.</param>
    /// <param name="suggestedName">The name of a new file, without its extension.</param>
    /// <returns>Where the figure was saved, or <see langword="null"/> if the user cancelled.</returns>
    Task<FigureLocation?> SaveAsync(byte[] dump, FigureLocation? location, string suggestedName);
}
