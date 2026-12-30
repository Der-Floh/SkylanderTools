using System.ComponentModel;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data.Updates;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;

namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <inheritdoc cref="IAppUpdater"/>
public sealed class AppUpdater(
    IUpdateService updates,
    IAppInstallation installation,
    IAppLifetimeService lifetime,
    ISettingsService settings,
    ILogger<AppUpdater> logger) : IAppUpdater
{
    private bool _restartAfterInstall;
    private bool _isInstallStarted;

    public bool CanInstallUpdates => installation.CanInstallUpdates;

    public string? ReadyVersion => installation.PreparedVersion;

    private bool IsInstallWanted => _restartAfterInstall || settings.Current.Update.InstallAutomatically;

    public async Task<bool> PrepareAsync(AppRelease release, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(release);
        if (release.Version == ReadyVersion)
            return true;
        if (FindInstallableAsset(release) is not { } asset || installation.UpdateDownloadPath is not { } downloadPath)
            return false;

        try
        {
            await updates.DownloadAsync(asset, downloadPath, cancellationToken);
            await installation.PrepareUpdateAsync(downloadPath, release.Version, cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            throw new UpdateException(ex.Message, ex);
        }
        finally
        {
            DeleteDownload(downloadPath);
        }

        logger.LogInformation("Update {Version} is ready to be installed", release.Version);
        return true;
    }

    public void RestartToInstall()
    {
        _restartAfterInstall = true;
        lifetime.Close();
    }

    public void InstallIfReady()
    {
        if (ReadyVersion is not { } version || _isInstallStarted || !IsInstallWanted)
            return;

        try
        {
            installation.InstallPreparedUpdate(_restartAfterInstall);
            _isInstallStarted = true;
            logger.LogInformation("Installing update {Version}, restart={Restart}", version, _restartAfterInstall);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            logger.LogError(ex, "The installer of update {Version} could not be started", version);
        }
    }

    // Without a checksum, a damaged download would be noticed too late.
    private ReleaseAsset? FindInstallableAsset(AppRelease release)
        => installation.UpdateAssetName is { } name
            ? release.Assets.FirstOrDefault(asset => asset.Sha256 is not null && string.Equals(asset.Name, name, StringComparison.OrdinalIgnoreCase))
            : null;

    private void DeleteDownload(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The downloaded update {Path} could not be deleted", path);
        }
    }
}
