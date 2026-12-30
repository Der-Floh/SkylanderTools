using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Updates;

namespace SkylanderTools.Common.Avalonia.Service.UpdateServ;

/// <summary>Compares the running version with the newest release on GitHub and downloads its files.</summary>
public sealed class GitHubUpdateService : IUpdateService, IDisposable
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/Der-Floh/SkylanderTools/releases/latest";
    private const string ReleasePageUrl = AppInfo.RepositoryUrl + "/releases/tag/";
    private const string GitHubJsonMediaType = "application/vnd.github+json";
    private const string Sha256DigestPrefix = "sha256:";
    private const char TagPrefix = 'v';

    private static readonly TimeSpan ReleaseTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);

    private readonly HttpClient _http;
    private readonly ILogger<GitHubUpdateService> _logger;

    public GitHubUpdateService(AppInfo app, ILogger<GitHubUpdateService> logger)
        : this(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, app, AppVersion.Current, logger) { }

    internal GitHubUpdateService(HttpClient http, AppInfo app, string currentVersion, ILogger<GitHubUpdateService> logger)
    {
        _http = http;
        _logger = logger;
        CurrentVersion = currentVersion;
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(app.PackageName, currentVersion));
    }

    public string CurrentVersion { get; }

    public bool CanCheck => CurrentVersion != AppVersion.Unreleased;

    public async Task<AppRelease?> FindNewerReleaseAsync(CancellationToken cancellationToken = default)
    {
        if (!CanCheck)
            throw new InvalidOperationException("A development build has no version to compare with the releases.");

        AppRelease? newest;
        try
        {
            newest = await ReadNewestReleaseAsync(cancellationToken);
        }
        catch (Exception ex) when (IsUnreachable(ex, cancellationToken))
        {
            throw new UpdateException(ex.Message, ex);
        }

        _logger.LogInformation("Newest release: {Version}", newest?.Version);
        return newest is not null && IsNewer(newest.Version, CurrentVersion) ? newest : null;
    }

    public async Task DownloadAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentException.ThrowIfNullOrEmpty(destinationPath);

        using var timeout = CreateTimeout(DownloadTimeout, cancellationToken);
        _logger.LogInformation("Downloading {Asset}: bytes={Size}", asset.Name, asset.Size);
        try
        {
            using var response = await _http.GetAsync(asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destinationPath))!);
            await using (var file = File.Create(destinationPath))
                await response.Content.CopyToAsync(file, timeout.Token);

            await VerifyAsync(asset, destinationPath, timeout.Token);
        }
        catch (Exception ex) when (IsUnreachable(ex, cancellationToken) || ex is InvalidDataException or UnauthorizedAccessException)
        {
            throw new UpdateException(ex.Message, ex);
        }
    }

    public void Dispose() => _http.Dispose();

    private static async Task VerifyAsync(ReleaseAsset asset, string path, CancellationToken cancellationToken)
    {
        var size = new FileInfo(path).Length;
        if (size != asset.Size)
            throw new InvalidDataException($"The download of {asset.Name} is incomplete: {size} of {asset.Size} bytes arrived.");
        if (asset.Sha256 is null)
            return;

        await using var file = File.OpenRead(path);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, cancellationToken));
        if (!string.Equals(hash, asset.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The download of {asset.Name} doesn't match the checksum GitHub lists for it.");
    }

    private async Task<AppRelease?> ReadNewestReleaseAsync(CancellationToken cancellationToken)
    {
        using var timeout = CreateTimeout(ReleaseTimeout, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUrl);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(GitHubJsonMediaType));
        using var response = await _http.SendAsync(request, timeout.Token);
        // GitHub's answer as long as only prereleases are out.
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        await using var content = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var release = await JsonDocument.ParseAsync(content, cancellationToken: timeout.Token);
        return ReadRelease(release.RootElement);
    }

    private static AppRelease ReadRelease(JsonElement release)
    {
        var tag = GetString(release, "tag_name") ?? throw new JsonException("The release has no tag_name.");
        return new AppRelease
        {
            Version = tag.TrimStart(TagPrefix),
            PageUrl = new Uri(ReleasePageUrl + Uri.EscapeDataString(tag)),
            Assets = release.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array
                ? [.. assets.EnumerateArray().Select(ReadAsset).OfType<ReleaseAsset>()]
                : [],
        };
    }

    private static ReleaseAsset? ReadAsset(JsonElement asset)
        => GetString(asset, "name") is { } name
            && Uri.TryCreate(GetString(asset, "browser_download_url"), UriKind.Absolute, out var downloadUrl)
            && asset.TryGetProperty("size", out var size) && size.TryGetInt64(out var bytes)
                ? new ReleaseAsset { Name = name, DownloadUrl = downloadUrl, Size = bytes, Sha256 = ReadSha256(asset) }
                : null;

    // GitHub lists checksums with their method, such as "sha256:3ee6…".
    private static string? ReadSha256(JsonElement asset)
        => GetString(asset, "digest") is { } digest && digest.StartsWith(Sha256DigestPrefix, StringComparison.OrdinalIgnoreCase)
            ? digest[Sha256DigestPrefix.Length..]
            : null;

    private static string? GetString(JsonElement element, string property)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // A release counts as later than its own prereleases.
    private static bool IsNewer(string candidate, string current)
    {
        if (!TryParseVersion(candidate, out var candidateNumber, out var isCandidatePrerelease)
            || !TryParseVersion(current, out var currentNumber, out var isCurrentPrerelease))
            return false;

        var order = candidateNumber.CompareTo(currentNumber);
        return order > 0 || (order == 0 && isCurrentPrerelease && !isCandidatePrerelease);
    }

    private static bool TryParseVersion(string text, out Version number, out bool isPrerelease)
    {
        var parts = text.Split('+')[0].Split('-', 2);
        isPrerelease = parts.Length > 1;
        var isValid = Version.TryParse(parts[0], out var version);
        number = version ?? new Version();
        return isValid;
    }

    private static CancellationTokenSource CreateTimeout(TimeSpan delay, CancellationToken cancellationToken)
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(delay);
        return timeout;
    }

    private static bool IsUnreachable(Exception exception, CancellationToken cancellationToken)
        => exception is HttpRequestException or IOException or JsonException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
