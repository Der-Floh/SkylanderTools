using System.Globalization;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The level of a figure and how far it is on its way to the next one.</summary>
/// <param name="Level">The level.</param>
/// <param name="LevelShare">The level as a share of the highest one, from 0 to 1.</param>
/// <param name="NextLevelShare">How much of the way to the next level is done, from 0 to 1.</param>
/// <param name="NextLevelText">What is missing for the next level.</param>
public sealed record LevelProgress(int Level, double LevelShare, double NextLevelShare, string NextLevelText)
{
    private const double FullCircle = 360;

    public string LevelText => $"Level {Level}";

    /// <summary>The level as an angle, for the ring around the picture.</summary>
    public double LevelAngle => LevelShare * FullCircle;

    public static LevelProgress Create(int level, int maxLevel, uint experience, uint giantsExperienceCap)
    {
        var levelShare = Math.Min(1, (double)level / maxLevel);
        if (level >= maxLevel)
            return new(level, levelShare, 1, "Highest level");

        var start = SkylanderLevels.GetExperience(level, giantsExperienceCap);
        var end = SkylanderLevels.GetExperience(level + 1, giantsExperienceCap);
        return new(level, levelShare, (double)(experience - start) / (end - start),
            string.Create(CultureInfo.InvariantCulture, $"{end - experience:N0} more to level {level + 1}"));
    }
}
