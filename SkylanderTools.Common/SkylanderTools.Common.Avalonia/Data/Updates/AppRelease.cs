namespace SkylanderTools.Common.Avalonia.Data.Updates;

/// <summary>A released version of the app.</summary>
public sealed record AppRelease
{
    public required string Version { get; init; }

    /// <summary>The page of the release, which offers its downloads.</summary>
    public required Uri PageUrl { get; init; }

    public IReadOnlyList<ReleaseAsset> Assets { get; init; } = [];
}
