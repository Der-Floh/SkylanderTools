namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>A copy that no setup installed, such as a portable copy or an AppImage, which can't update itself.</summary>
public sealed class StandaloneAppInstallation : IAppInstallation
{
    private const string NotInstalledMessage = "This copy of the app wasn't installed with its setup, so it can't update itself.";

    public bool CanInstallUpdates => false;
    public string? UpdateAssetName => null;
    public string? UpdateDownloadPath => null;
    public string? PreparedVersion => null;

    public Task PrepareUpdateAsync(string releaseFilePath, string version, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException(NotInstalledMessage);

    public void InstallPreparedUpdate(bool restart) => throw new InvalidOperationException(NotInstalledMessage);
}
