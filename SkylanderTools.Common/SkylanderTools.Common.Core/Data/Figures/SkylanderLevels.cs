namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Maps an experience total to its level.</summary>
/// <remarks>
/// The threshold table's level 24 entry (306100) is an interpolated placeholder, not an
/// authoritative value: the real game/tool data has level 24's threshold (203300) lower than
/// level 23's (276100), which would make level 23 unreachable under unconditional ascending-order
/// checks. 306100 keeps the table monotonic and every level reachable - replace it if an
/// authoritative value is ever found. Levels 1-10 and 15-30 match the real game's data exactly.
/// </remarks>
public static class SkylanderLevels
{
    /// <summary>The highest level a Skylander can reach.</summary>
    public const int MaxLevel = 30;

    /// <summary>The experience total required to reach <see cref="MaxLevel"/>.</summary>
    public const uint MaxExperience = 512000;

    private static readonly uint[] Thresholds =
    [
        0, 1000, 2200, 3800, 6000, 9000, 13000, 18200, 24800, 33000,
        42700, 53900, 66600, 80800, 96500, 113700, 132400, 152600, 174300, 197500,
        222200, 248400, 276100, 306100, 336000, 368200, 401900, 437100, 473800, 512000,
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
