using System.Diagnostics;

using Avalonia.Platform.Storage;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace SkylanderTools.Common.Avalonia.Service.LauncherServ;

/// <inheritdoc cref="ILauncherService"/>
/// <summary>Creates the service on top of the app's root view.</summary>
/// <param name="topLevelProvider">Provides the root view that gives access to the platform's launcher.</param>
public sealed class LauncherService(ITopLevelProvider topLevelProvider) : ILauncherService
{
    /// <inheritdoc/>
    public Task OpenUrlAsync(string url)
        => topLevelProvider.GetTopLevel().Launcher.LaunchUriAsync(new Uri(url));

    /// <inheritdoc/>
    public Task RevealFileAsync(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            Process.Start("explorer.exe", $"/select,\"{path}\"").Dispose();
            return Task.CompletedTask;
        }

        // There is no common way to select a file on Linux, so only its folder is opened.
        return OpenFolderAsync(Path.GetDirectoryName(path)!);
    }

    /// <inheritdoc/>
    public Task OpenFolderAsync(string path)
        => topLevelProvider.GetTopLevel().Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path));
}
