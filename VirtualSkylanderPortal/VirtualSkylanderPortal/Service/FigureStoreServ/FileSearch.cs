namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Finds files in folders that the user has chosen.</summary>
internal static class FileSearch
{
    // Links can lead in circles. Windows also calls everything in OneDrive a link.
    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = true,
        MatchCasing = MatchCasing.CaseInsensitive,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | (OperatingSystem.IsWindows() ? default : FileAttributes.ReparsePoint),
    };

    /// <summary>Finds all files with an extension in a folder and its subfolders. There are none in a folder that doesn't exist.</summary>
    /// <param name="folder">The path of the folder.</param>
    /// <param name="extension">The extension with its dot.</param>
    public static IEnumerable<FileInfo> Find(string folder, string extension)
        => new DirectoryInfo(folder) is { Exists: true } directory ? directory.EnumerateFiles($"*{extension}", Options) : [];
}
