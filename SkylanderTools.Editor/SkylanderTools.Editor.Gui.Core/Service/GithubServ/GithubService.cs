using System.Net.Http;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace SkylanderTools.Editor.Gui.Core.Service.GithubServ;

/// <inheritdoc cref="IGithubService"/>
public sealed class GithubService : IGithubService
{
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    private readonly ILogger<GithubService> _logger;

    /// <summary>Creates the service with the logger used to report update-check outcomes.</summary>
    public GithubService(ILogger<GithubService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<bool> HasUpdateAsync(string repoOwner, string repoName, Version currentVersion)
    {
        try
        {
            var url = $"https://api.github.com/repos/{repoOwner}/{repoName}/releases/latest";
            _logger.LogDebug("Checking for updates: {Owner}/{Repo}, current={CurrentVersion}", repoOwner, repoName, currentVersion);

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd(repoName.Replace('-', '_'));

            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Update check failed: HTTP {StatusCode}", response.StatusCode);
                return false;
            }

            var jsonString = await response.Content.ReadAsStringAsync();
            using var jsonDocument = JsonDocument.Parse(jsonString);

            if (!jsonDocument.RootElement.TryGetProperty("tag_name", out var tagElement))
            {
                _logger.LogWarning("Update check: GitHub response missing tag_name");
                return false;
            }

            var latestVersionString = tagElement.GetString();
            if (string.IsNullOrWhiteSpace(latestVersionString))
                return false;

            if (!Version.TryParse(latestVersionString?.TrimStart('v'), out var latestVersion))
            {
                _logger.LogWarning("Update check: could not parse version tag '{Tag}'", latestVersionString);
                return false;
            }

            var hasUpdate = latestVersion > currentVersion;
            _logger.LogInformation("Update check: current={Current}, latest={Latest}, hasUpdate={HasUpdate}", currentVersion, latestVersion, hasUpdate);
            return hasUpdate;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Update check failed");
            return false;
        }
    }
}
