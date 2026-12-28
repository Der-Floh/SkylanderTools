namespace SkylanderTools.Editor.Controls;

/// <summary>What a child of an <see cref="UpgradeTreePanel"/> shows.</summary>
public enum UpgradeTreePart
{
    Base,

    /// <summary>The lines from the base upgrades to both paths.</summary>
    Fork,

    PathA,

    PathB,

    /// <summary>The lines from both paths to the special upgrades.</summary>
    Merge,

    /// <summary>The Soul Gem and what comes with it.</summary>
    Specials,
}
