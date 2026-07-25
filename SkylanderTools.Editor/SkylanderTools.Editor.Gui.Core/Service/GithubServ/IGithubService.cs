namespace SkylanderTools.Editor.Gui.Core.Service.GithubServ;

/// <summary>Checks GitHub for a newer release. Registered in DI as scaffolding for a planned
/// update-check feature; not yet wired into any startup or UI flow.</summary>
public interface IGithubService
{
    /// <summary>Returns whether the repo's latest release tag is newer than <paramref name="currentVersion"/>.</summary>
    /// <param name="repoOwner">The GitHub repository owner.</param>
    /// <param name="repoName">The GitHub repository name.</param>
    /// <param name="currentVersion">The version to compare the latest release against.</param>
    /// <returns><see langword="true"/> if a newer release exists; <see langword="false"/> on any failure.</returns>
    Task<bool> HasUpdateAsync(string repoOwner, string repoName, Version currentVersion);
}
