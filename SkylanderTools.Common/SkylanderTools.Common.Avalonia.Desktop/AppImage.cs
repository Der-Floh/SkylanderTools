namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>The AppImage that the app was started from. Its content stays open while the app runs, so the file can be replaced, moved or
/// deleted meanwhile.</summary>
/// <param name="path">Where the file is.</param>
/// <param name="contentFolder">Where its content appears while the app runs.</param>
internal sealed class AppImage(string path, string contentFolder)
{
    public const string Extension = ".AppImage";

    public string Path { get; set; } = path;

    public string ContentFolder => contentFolder;

    /// <summary>Gets the path of a hidden file beside the AppImage, which can take its place in one step.</summary>
    public string GetHiddenSibling(string suffix)
        => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, $".{System.IO.Path.GetFileName(Path)}{suffix}");
}
