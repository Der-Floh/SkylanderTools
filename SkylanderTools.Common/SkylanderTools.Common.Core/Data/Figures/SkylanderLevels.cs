namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Maps a Skylander's experience total to its level.</summary>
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

    /// <summary>Computes the level corresponding to an experience total.</summary>
    /// <param name="experience">The Skylander's current experience total.</param>
    /// <returns>The Skylander's level, from 1 to <see cref="MaxLevel"/>.</returns>
    public static int GetLevel(uint experience)
    {
        for (var i = 1; i < Thresholds.Length; i++)
        {
            if (experience < Thresholds[i])
                return i;
        }
        return Thresholds.Length;
    }
}
