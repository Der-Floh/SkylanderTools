namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>Where a Linux desktop looks for the apps of a single user.</summary>
/// <param name="Programs">The folder for programs, as its real path without links. An AppImage only knows its own real path.</param>
/// <param name="Data">The folder for app menu entries, icons and what apps store.</param>
internal sealed record UserFolders(string Programs, string Data)
{
    public static UserFolders Current { get; } = new(
        ResolveLinks(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin")),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify));

    /// <summary>Gets the real path of a folder that can lead through links, such as the home folders of some distributions.</summary>
    public static string ResolveLinks(string folder)
    {
        var path = Path.GetPathRoot(folder)!;
        foreach (var name in Path.GetRelativePath(path, folder).Split(Path.DirectorySeparatorChar))
        {
            path = Path.Combine(path, name);
            if (Directory.Exists(path) && Directory.ResolveLinkTarget(path, returnFinalTarget: true) is { } target)
                path = ResolveLinks(target.FullName);
        }
        return path;
    }
}
