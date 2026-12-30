namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Maps the experience total of a Skylander or vehicle to its level.</summary>
public static class SkylanderLevels
{
    /// <summary>The highest level a Skylander or vehicle can reach.</summary>
    public const int MaxLevel = 20;

    private static readonly uint[] Thresholds =
    [
        0, 1000, 2200, 3800, 6000, 9000, 13000, 18200, 24800, 33000,
        42700, 53900, 66600, 80800, 96500, 113700, 132400, 152600, 174300, 197500,
    ];

    /// <summary>The most experience Spyro's Adventure stores on a figure (levels 1-10).</summary>
    public const uint SpyrosAdventureExperienceCap = 33000;

    /// <summary>The most experience Giants stores on a figure made for SWAP Force or later (levels 10-15).</summary>
    public const uint GiantsExperienceCap = 63500;

    /// <summary>The most experience Giants stores on its own and Spyro's Adventure figures, and the one that
    /// vehicle levels are based on.</summary>
    public const uint EarlyFigureGiantsExperienceCap = 65535;

    private const uint SharedLevelsExperience = SpyrosAdventureExperienceCap + GiantsExperienceCap;

    private const int YearCodeShift = 12;
    private const int SwapForceYearCode = 2;

    /// <summary>The most experience Giants stores on a figure, which depends on the game it was made for.</summary>
    /// <param name="variant">The figure's variant id, whose top four bits are the year code.</param>
    public static uint GetGiantsExperienceCap(ushort variant)
        => variant >> YearCodeShift < SwapForceYearCode ? EarlyFigureGiantsExperienceCap : GiantsExperienceCap;

    /// <summary>The highest level that a Skylander reaches in a game.</summary>
    public static int GetMaxLevel(SkylanderGame game) => game switch
    {
        SkylanderGame.SpyrosAdventure => 10,
        SkylanderGame.Giants => 15,
        _ => MaxLevel,
    };

    /// <summary>The most experience that a game stores on a figure. Giants goes on counting for a while after its highest level.</summary>
    /// <param name="game">The game.</param>
    /// <param name="giantsExperienceCap">The figure's cap for the Giants share of its experience.</param>
    public static uint GetMaxExperience(SkylanderGame game, uint giantsExperienceCap = GiantsExperienceCap)
        => game is SkylanderGame.Giants ? SpyrosAdventureExperienceCap + giantsExperienceCap : GetExperience(GetMaxLevel(game), giantsExperienceCap);

    /// <summary>Computes the level corresponding to an experience total.</summary>
    /// <param name="experience">The current experience total.</param>
    /// <param name="giantsExperienceCap">The figure's cap for the Giants share of its experience. A higher cap
    /// moves every level above 15 up by the difference.</param>
    /// <returns>The level, from 1 to <see cref="MaxLevel"/>.</returns>
    public static int GetLevel(uint experience, uint giantsExperienceCap = GiantsExperienceCap)
    {
        if (experience > SharedLevelsExperience)
            experience = Math.Max(SharedLevelsExperience, experience - (giantsExperienceCap - GiantsExperienceCap));

        return Array.FindLastIndex(Thresholds, threshold => experience >= threshold) + 1;
    }

    /// <summary>Computes the experience total that is needed to reach a level.</summary>
    /// <param name="level">The level, from 1 to <see cref="MaxLevel"/>.</param>
    /// <param name="giantsExperienceCap">The figure's cap for the Giants share of its experience.</param>
    public static uint GetExperience(int level, uint giantsExperienceCap = GiantsExperienceCap)
    {
        var threshold = Thresholds[level - 1];
        return threshold > SharedLevelsExperience ? threshold + giantsExperienceCap - GiantsExperienceCap : threshold;
    }
}
