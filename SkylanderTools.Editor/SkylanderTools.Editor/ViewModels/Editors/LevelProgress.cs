using System.Globalization;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The level of a figure and how far it is on its way to the next one.</summary>
/// <param name="Level">The level.</param>
/// <param name="NextLevelShare">How much of the way to the next level is done, from 0 to 1.</param>
/// <param name="NextLevelText">What is missing for the next level.</param>
public sealed record LevelProgress(int Level, double NextLevelShare, string NextLevelText)
{
    private const double FullCircle = 360;

    // The round ends of the ring would already meet shortly before a level is complete.
    private const double OpenCircle = 348;

    public string LevelText => $"Level {Level}";

    /// <summary>The way to the next level as an angle, for the ring around the picture. Only the highest level closes the ring.</summary>
    public double RingAngle => NextLevelShare < 1 ? NextLevelShare * OpenCircle : FullCircle;

    /// <summary>Gets the experience at which every level starts.</summary>
    public static IReadOnlyList<double> GetLevelStarts(int maxLevel, Func<int, uint> getExperience)
        => [.. Enumerable.Range(1, maxLevel).Select(level => (double)getExperience(level))];

    /// <param name="level">The level.</param>
    /// <param name="experience">The experience total.</param>
    /// <param name="levelStarts">The experience at which every level starts.</param>
    public static LevelProgress Create(int level, uint experience, IReadOnlyList<double> levelStarts)
    {
        if (level >= levelStarts.Count)
            return new(level, 1, "Highest level");

        var (start, end) = (levelStarts[level - 1], levelStarts[level]);
        return new(level, (experience - start) / (end - start),
            string.Create(CultureInfo.InvariantCulture, $"{end - experience:N0} more to level {level + 1}"));
    }
}
