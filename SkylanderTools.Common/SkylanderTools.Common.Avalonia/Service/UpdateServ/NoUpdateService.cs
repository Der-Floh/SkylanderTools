using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Updates;

namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>For copies that don't look for newer releases, such as the web version.</summary>
public sealed class NoUpdateService : IUpdateService
{
    public string CurrentVersion => AppVersion.Current;
    public bool CanCheck => false;

    public Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default) => Task.FromResult<AppRelease?>(null);

    public Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("This copy of the app doesn't download releases.");
}
