namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Where the virtual portal keeps its figure files unless the user chooses another folder.</summary>
/// <param name="Folder">The absolute path of the folder.</param>
public sealed record VirtualFigureStoreOptions(string Folder)
{
    // On Windows, the setup installs into the app's folder in the local application data, and uninstalling deletes that.
    private static readonly Environment.SpecialFolder UserData =
        OperatingSystem.IsWindows() ? Environment.SpecialFolder.ApplicationData : Environment.SpecialFolder.LocalApplicationData;

    /// <summary>The folder in the user's application data.</summary>
    public static VirtualFigureStoreOptions Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(UserData, Environment.SpecialFolderOption.Create),
        "VirtualSkylanderPortal",
        "Figures"));
}
