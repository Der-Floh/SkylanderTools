using System.Globalization;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.UpdateServ;

using Velopack.Locators;

namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>An app that runs from an AppImage, which updates itself by putting the AppImage of a newer release in its place.</summary>
[SupportedOSPlatform("linux")]
internal sealed class AppImageInstallation(AppImage appImage, IVelopackLocator locator, ILogger<AppImageInstallation> logger) : IAppInstallation
{
    private const string PartialSuffix = ".partial";
    private const string PreparedSuffix = ".update";
    private const int SignatureLength = 11;
    private const UnixFileMode Executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    private string? _preparedPath;

    public bool CanInstallUpdates => true;

    public string UpdateAssetName => $"{locator.AppId}-{locator.Channel}{AppImage.Extension}";

    public string UpdateDownloadPath => appImage.GetHiddenSibling(PartialSuffix);

    public string? PreparedVersion { get; private set; }

    public async Task PrepareUpdateAsync(string releaseFilePath, string version, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(releaseFilePath);
        ArgumentException.ThrowIfNullOrEmpty(version);

        if (!await IsAppImageAsync(releaseFilePath, cancellationToken))
            throw new InvalidDataException("The release file isn't an AppImage.");

        File.SetUnixFileMode(releaseFilePath, File.GetUnixFileMode(releaseFilePath) | Executable);
        var preparedPath = appImage.GetHiddenSibling(PreparedSuffix);
        File.Move(releaseFilePath, preparedPath, overwrite: true);
        (_preparedPath, PreparedVersion) = (preparedPath, version);
    }

    public void InstallPreparedUpdate(bool restart)
    {
        var preparedPath = _preparedPath ?? throw new InvalidOperationException("No update has been downloaded yet.");
        if (!File.Exists(appImage.Path))
        {
            logger.LogInformation("{AppImage} was deleted, so its update is dropped", appImage.Path);
            File.Delete(preparedPath);
            return;
        }

        if (File.Exists(preparedPath))
            ReplaceAppImage(preparedPath);
        else
            logger.LogInformation("Another window has already installed the update of {AppImage}", appImage.Path);

        if (restart)
            StartAfterExit();
    }

    // Only within a folder the file changes in one step, and the app can have moved since the download.
    private void ReplaceAppImage(string preparedPath)
    {
        var siblingPath = appImage.GetHiddenSibling(PreparedSuffix);
        if (siblingPath != preparedPath)
            File.Move(preparedPath, siblingPath, overwrite: true);
        File.Move(siblingPath, appImage.Path, overwrite: true);
    }

    private void StartAfterExit()
    {
        var updater = locator.UpdateExePath!;
        var processId = locator.Process.GetCurrentProcessId().ToString(CultureInfo.InvariantCulture);
        locator.Process.StartProcess(updater, ["start", "--waitPid", processId, "--rootDir", appImage.Path], Path.GetDirectoryName(updater)!, showWindow: false);
    }

    // An AppImage is a program with a signature of its own after that of all programs.
    private static async Task<bool> IsAppImageAsync(string path, CancellationToken cancellationToken)
    {
        var signature = new byte[SignatureLength];
        await using var file = File.OpenRead(path);
        await file.ReadAtLeastAsync(signature, SignatureLength, throwOnEndOfStream: false, cancellationToken);
        return signature.AsSpan().StartsWith("\u007FELF"u8) && signature.AsSpan().EndsWith("AI\u0002"u8);
    }
}
