using SkylanderTools.Common.Avalonia.Data.Updates;
using SkylanderTools.Common.Avalonia.Service.UpdateServ;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>Knows the releases that the test tells it.</summary>
internal sealed class FakeUpdateService : IUpdateService
{
    public static byte[] Download { get; } = [1, 2, 3];

    public string CurrentVersion { get; init; } = "1.0.0";

    public bool CanCheck { get; init; } = true;

    public AppRelease? NewerRelease { get; init; }

    public string? Failure { get; init; }

    public string? DownloadFailure { get; init; }

    public int CheckCount { get; private set; }

    public List<ReleaseAsset> Downloads { get; } = [];

    public Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default)
    {
        CheckCount++;
        return Failure is null ? Task.FromResult(NewerRelease) : throw new UpdateException(Failure, new HttpRequestException(Failure));
    }

    public async Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
    {
        if (DownloadFailure is not null)
            throw new UpdateException(DownloadFailure, new HttpRequestException(DownloadFailure));

        Downloads.Add(asset);
        await File.WriteAllBytesAsync(destinationPath, Download, cancellationToken);
    }
}
