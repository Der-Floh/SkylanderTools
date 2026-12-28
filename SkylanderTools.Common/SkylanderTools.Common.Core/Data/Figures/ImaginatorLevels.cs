namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>Maps the experience total of a self-made Imaginator to its level.</summary>
public static class ImaginatorLevels
{
    /// <summary>The highest level a self-made Imaginator can reach. The game stops earlier, at level 15 plus one for every
    /// Sensei that was used.</summary>
    public const int MaxLevel = 80;

    private const int FirstOwnLevel = SkylanderLevels.MaxLevel + 1;
    private const uint FirstOwnLevelExperience = 220000;
    private const uint ExperiencePerOwnLevel = 20000;

    private static readonly uint[] Thresholds = [.. Enumerable.Range(1, MaxLevel).Select(GetExperience)];

    /// <summary>Computes the level corresponding to an experience total.</summary>
    /// <returns>The level, from 1 to <see cref="MaxLevel"/>.</returns>
    public static int GetLevel(uint experience) => Array.FindLastIndex(Thresholds, threshold => experience >= threshold) + 1;

    /// <summary>Computes the experience total that is needed to reach a level.</summary>
    /// <param name="level">The level, from 1 to <see cref="MaxLevel"/>.</param>
    public static uint GetExperience(int level) => level < FirstOwnLevel
        ? SkylanderLevels.GetExperience(level)
        : FirstOwnLevelExperience + ((uint)(level - FirstOwnLevel) * ExperiencePerOwnLevel);
}
