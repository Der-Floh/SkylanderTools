namespace SkylanderTools.Common.Avalonia.Data;

/// <summary>What each of the apps that share this library has of its own.</summary>
public sealed record AppInfo
{
    public const string RepositoryUrl = "https://github.com/Der-Floh/SkylanderTools";

    public required string Name { get; init; }

    /// <summary>Names the app's release files, its install folder and its data folder.</summary>
    public required string PackageName { get; init; }

    /// <summary>Whether the app opens files wherever they are: those that it is started with and those that the user picks.</summary>
    public bool OpensFiles { get; init; }

    /// <summary>Whether the app can take the colours of the open figure's element.</summary>
    public bool HasElementColors { get; init; }

    /// <summary>Whether the app shows hats.</summary>
    public bool HasHats { get; init; }

    /// <summary>Whether the app can be used with a controller.</summary>
    public bool HasController { get; init; }
}
