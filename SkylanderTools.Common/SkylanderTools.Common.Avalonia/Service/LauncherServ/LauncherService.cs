using System.Diagnostics;
using System.Runtime.InteropServices;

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
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return StartProcess("explorer.exe", $"/select,\"{path}\"");
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return StartProcess("open", $"-R \"{path}\"");

        // There is no common way to select a file on Linux, so only its folder is opened.
        return topLevelProvider.GetTopLevel().Launcher.LaunchDirectoryInfoAsync(new FileInfo(path).Directory!);
    }

    private static Task StartProcess(string fileName, string arguments)
    {
        Process.Start(fileName, arguments)?.Dispose();
        return Task.CompletedTask;
    }
}
