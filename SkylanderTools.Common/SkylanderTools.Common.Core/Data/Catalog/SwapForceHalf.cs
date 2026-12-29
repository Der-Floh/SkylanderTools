namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A half of a SWAP Force figure. Every top fits on every bottom, and each has a chip of its own.</summary>
public enum SwapForceHalf
{
    /// <summary>The half that also stores the level, the gold, the hat and the quests of the figure.</summary>
    Top,

    /// <summary>The half that gives the figure its <see cref="Catalog.SwapSkill"/>.</summary>
    Bottom,
}
