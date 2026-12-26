namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>The installed copy of the app and, where its installer supports it, the means to replace itself with a newer release.</summary>
public interface IAppInstallation
{
    /// <summary>Whether this copy can install newer releases by itself, as a copy installed with the Windows setup can.</summary>
    bool CanInstallUpdates { get; }

    /// <summary>The name of the release file this copy updates itself from, or <see langword="null"/> when it can't.</summary>
    string? UpdateAssetName { get; }

    /// <summary>Where that file is saved while it downloads, or <see langword="null"/> when this copy can't install updates.</summary>
    string? UpdateDownloadPath { get; }

    /// <summary>The version that is ready to be installed, or <see langword="null"/>.</summary>
    string? PreparedVersion { get; }

    /// <summary>Turns a downloaded release file into an update that is ready to be installed.</summary>
    /// <param name="releaseFilePath">The downloaded file named <see cref="UpdateAssetName"/>.</param>
    /// <param name="version">The version the file must contain.</param>
    /// <param name="cancellationToken">Cancels the preparation.</param>
    /// <exception cref="InvalidDataException">The file doesn't hold this app at that version.</exception>
    Task PrepareUpdateAsync(string releaseFilePath, string version, CancellationToken cancellationToken = default);

    /// <summary>Starts the installer of the prepared update, which waits for the app to exit before it replaces it.</summary>
    /// <param name="restart">Whether to start the new version once it is installed.</param>
    void InstallPreparedUpdate(bool restart);
}
