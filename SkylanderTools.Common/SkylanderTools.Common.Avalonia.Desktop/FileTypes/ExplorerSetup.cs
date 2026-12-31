using SkylanderTools.Common.Avalonia.Data;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>What Windows Explorer has to know about this copy of the app.</summary>
/// <param name="ProgramPath">The program that opens the files.</param>
/// <param name="LibraryPath">The library that came with the app and tells Explorer the icon of each file. Builds that aren't made for a release
/// don't have it.</param>
/// <param name="Folder">The folder for this version of the library and its icons. It isn't the folder of the app, because Explorer keeps a library
/// in use that it has loaded once, and that would get in the way of updates.</param>
/// <param name="IsInstalled">Whether the app came with the setup, and isn't a portable copy.</param>
internal sealed record ExplorerSetup(string ProgramPath, string LibraryPath, string Folder, bool IsInstalled)
{
    public static ExplorerSetup Create(AppInfo app, bool isInstalled)
    {
        var name = $"{app.PackageName}.Explorer";
        return new(
            Environment.ProcessPath!,
            Path.Combine(AppContext.BaseDirectory, name + ".dll"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), name, AppVersion.Current),
            isInstalled);
    }
}
