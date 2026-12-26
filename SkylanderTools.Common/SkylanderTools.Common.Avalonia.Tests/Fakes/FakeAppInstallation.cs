using SkylanderTools.Common.Avalonia.Service.UpdateServ;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>A copy that was installed with the Windows setup.</summary>
internal sealed class FakeAppInstallation : IAppInstallation, IDisposable
{
    public const string AssetName = "Test.App-win-x64-Portable.zip";

    private readonly TemporaryFolder _folder = new();

    public bool CanInstallUpdates { get; init; } = true;

    public string? PreparationFailure { get; init; }

    public string? UpdateAssetName => CanInstallUpdates ? AssetName : null;

    public string? UpdateDownloadPath => CanInstallUpdates ? _folder.Combine(AssetName) : null;

    public string? PreparedVersion { get; private set; }

    /// <summary>Whether each installed update restarted the app.</summary>
    public List<bool> Installs { get; } = [];

    public async Task PrepareUpdateAsync(string releaseFilePath, string version, CancellationToken cancellationToken = default)
    {
        if (PreparationFailure is not null)
            throw new InvalidDataException(PreparationFailure);
        if (!(await File.ReadAllBytesAsync(releaseFilePath, cancellationToken)).SequenceEqual(FakeUpdateService.Download))
            throw new InvalidOperationException("The download isn't where it was asked for.");
        PreparedVersion = version;
    }

    public void InstallPreparedUpdate(bool restart) => Installs.Add(restart);

    public void Dispose() => _folder.Dispose();
}
