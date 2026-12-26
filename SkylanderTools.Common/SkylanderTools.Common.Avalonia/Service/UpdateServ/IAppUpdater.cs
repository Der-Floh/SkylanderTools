using SkylanderTools.Common.Avalonia.Data.Updates;

namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>Downloads a newer release into a copy that can install it, and installs it when the app closes.</summary>
public interface IAppUpdater
{
    /// <summary>Whether this copy can download and install newer releases by itself.</summary>
    bool CanInstallUpdates { get; }

    /// <summary>The version that is downloaded and waits to be installed, or <see langword="null"/>.</summary>
    string? ReadyVersion { get; }

    /// <summary>Downloads the release and readies it to be installed.</summary>
    /// <returns><see langword="false"/> when the release has no file this copy can install from, such as one without a checksum.</returns>
    /// <exception cref="UpdateException">The release couldn't be downloaded or readied.</exception>
    Task<bool> PrepareAsync(AppRelease release, CancellationToken cancellationToken = default);

    /// <summary>Closes the app so that the ready update is installed, and starts the new version after it.</summary>
    void RestartToInstall();

    /// <summary>Starts the installer of a ready update as the app exits. While automatic installs are turned off, only
    /// <see cref="RestartToInstall"/> installs it.</summary>
    void InstallIfReady();
}
