using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>Gives figure files the pictures of their figures on desktops where the file manager can't ask the app for them.</summary>
public interface IFileIconService
{
    /// <summary>Lets a file show its figure. Returns at once.</summary>
    /// <param name="path">The absolute path of a file that the app has just read or written.</param>
    /// <param name="figure">The figure in it.</param>
    void Show(string path, SkyObjectEntry figure);
}
