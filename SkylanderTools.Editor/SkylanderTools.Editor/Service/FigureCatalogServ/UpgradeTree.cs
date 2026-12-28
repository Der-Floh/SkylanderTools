namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>The upgrades that a figure offers. It stores the base upgrades first, then those of the path it is on, and then the Soul Gem.</summary>
/// <param name="Base">The upgrades that don't depend on a path.</param>
/// <param name="PathA">The first path.</param>
/// <param name="PathB">The second path, which has as many upgrades as the first one.</param>
/// <param name="SoulGem">The upgrade that comes with the Soul Gem.</param>
/// <param name="WowPow">The ability that came with a new pose, or <see langword="null"/> if the figure has none.</param>
/// <param name="SkyChi">The ability of a Sensei, or <see langword="null"/> for other figures.</param>
public sealed record UpgradeTree(
    IReadOnlyList<UpgradeInfo> Base,
    UpgradePathInfo PathA,
    UpgradePathInfo PathB,
    UpgradeInfo SoulGem,
    UpgradeInfo? WowPow = null,
    UpgradeInfo? SkyChi = null);

/// <summary>One of the two paths that a figure can take with its upgrades.</summary>
/// <param name="Name">The name of the path.</param>
/// <param name="Upgrades">Its upgrades.</param>
/// <param name="Description">What its upgrades improve, or <see langword="null"/> if that isn't known.</param>
public sealed record UpgradePathInfo(string Name, IReadOnlyList<UpgradeInfo> Upgrades, string? Description = null);

/// <summary>An upgrade of a figure.</summary>
/// <param name="Name">The name of the upgrade.</param>
/// <param name="Description">What it does, or <see langword="null"/> if that isn't known.</param>
/// <param name="Picture">Its picture, or <see langword="null"/> if it has none.</param>
public sealed record UpgradeInfo(string Name, string? Description = null, string? Picture = null);
