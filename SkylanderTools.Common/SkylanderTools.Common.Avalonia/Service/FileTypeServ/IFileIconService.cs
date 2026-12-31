namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>Gives figure files the pictures of their figures on desktops where the file manager can't ask the app for them.</summary>
public interface IFileIconService
{
    /// <summary>Lets a file and the figure files beside it show their figures. Nobody has to wait for that.</summary>
    /// <param name="path">The absolute path of a file that the app has just read or written.</param>
    Task ShowAsync(string path);
}
