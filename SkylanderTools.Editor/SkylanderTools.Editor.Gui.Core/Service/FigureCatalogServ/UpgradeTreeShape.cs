namespace SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

/// <summary>Which upgrades a kind of figure offers on top of the four base upgrades.</summary>
/// <param name="PathLength">How many upgrades each of the two paths has.</param>
/// <param name="ExtraAbility">The ability beside the Soul Gem, or <see langword="null"/> if there is none.</param>
public sealed record UpgradeTreeShape(int PathLength, ExtraAbility? ExtraAbility);

/// <summary>An ability that only some figures have.</summary>
/// <param name="Name">The name of the ability.</param>
/// <param name="Abbreviation">The short form of the name.</param>
public sealed record ExtraAbility(string Name, string Abbreviation)
{
    /// <summary>The ability of Skylanders that return with a new pose.</summary>
    public static ExtraAbility WowPow { get; } = new("Wow Pow", "WP");

    /// <summary>The ability of Senseis.</summary>
    public static ExtraAbility SkyChi { get; } = new("Sky-Chi", "SC");
}
