namespace SkylanderTools.Common.Avalonia.Service.LauncherServ;

/// <summary>Opens things in other programs of the operating system.</summary>
public interface ILauncherService
{
    /// <summary>Opens a web page in the default browser.</summary>
    /// <param name="url">The address of the page.</param>
    Task OpenUrlAsync(string url);

    /// <summary>Shows a file in the file manager, selected if the platform supports it.</summary>
    /// <param name="path">The absolute path of the file.</param>
    Task RevealFileAsync(string path);

    /// <summary>Shows the content of a folder in the file manager.</summary>
    /// <param name="path">The absolute path of the folder.</param>
    Task OpenFolderAsync(string path);
}
