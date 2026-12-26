using SkylanderTools.Common.Avalonia.Data.Updates;

namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>Finds out whether a release newer than the running version is out, and downloads its files.</summary>
public interface IUpdateService
{
    /// <summary>The version that runs.</summary>
    string CurrentVersion { get; }

    /// <summary>Whether this copy looks for newer releases. The web version, which is always the newest, and development builds don't.</summary>
    bool CanCheck { get; }

    /// <returns>The newest release, or <see langword="null"/> when the running version is the newest.</returns>
    /// <exception cref="UpdateException">The releases can't be reached or read.</exception>
    Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default);

    /// <summary>Downloads a file of a release and checks that it arrived whole and unchanged.</summary>
    /// <exception cref="UpdateException">The download failed, or it doesn't match the size or checksum of the release.</exception>
    Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default);
}
