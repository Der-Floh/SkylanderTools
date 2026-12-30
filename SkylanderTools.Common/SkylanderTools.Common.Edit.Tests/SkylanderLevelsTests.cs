using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkylanderLevelsTests
{
    [Theory]
    [InlineData(0u, 1)]
    [InlineData(999u, 1)]
    [InlineData(1000u, 2)]
    [InlineData(33000u, 10)]
    [InlineData(42700u, 11)]
    [InlineData(53900u, 12)]
    [InlineData(66600u, 13)]
    [InlineData(80800u, 14)]
    [InlineData(96500u, 15)]
    [InlineData(197500u, 20)]
    [InlineData(382128u, 20)]
    [InlineData(uint.MaxValue, 20)]
    public void GetLevel_MatchesTheGames(uint experience, int expectedLevel)
    {
        // Act
        var level = SkylanderLevels.GetLevel(experience);

        // Assert
        Assert.Equal(expectedLevel, level);
    }

    [Theory]
    [InlineData(33000u, 10)]
    [InlineData(96500u, 15)]
    [InlineData(113700u, 15)]
    [InlineData(115735u, 16)]
    [InlineData(134435u, 17)]
    [InlineData(154635u, 18)]
    [InlineData(176335u, 19)]
    [InlineData(199535u, 20)]
    public void GetLevel_FigureOfTheFirstTwoGames_NeedsMoreExperienceAboveLevelFifteen(uint experience, int expectedLevel)
        => Assert.Equal(expectedLevel, SkylanderLevels.GetLevel(experience, SkylanderLevels.GetGiantsExperienceCap(variant: 0x1801)));

    [Theory]
    [InlineData((ushort)0x1801)]
    [InlineData((ushort)0x2801)]
    public void GetExperience_IsExactlyWhereTheLevelBegins(ushort variant)
    {
        var cap = SkylanderLevels.GetGiantsExperienceCap(variant);

        for (var level = 2; level <= SkylanderLevels.MaxLevel; level++)
        {
            var experience = SkylanderLevels.GetExperience(level, cap);
            Assert.Equal(level, SkylanderLevels.GetLevel(experience, cap));
            Assert.Equal(level - 1, SkylanderLevels.GetLevel(experience - 1, cap));
        }
    }

    [Theory]
    [InlineData(SkylanderGame.SpyrosAdventure, 10, 33000u, 33000u)]
    [InlineData(SkylanderGame.Giants, 15, 96500u, 98535u)]
    [InlineData(SkylanderGame.SwapForce, 20, 197500u, 199535u)]
    [InlineData(SkylanderGame.Imaginators, 20, 197500u, 199535u)]
    public void EveryGame_EndsWithItsHighestLevel(SkylanderGame game, int expectedLevel, uint expectedExperience, uint expectedEarlyFigureExperience)
    {
        Assert.Equal(expectedLevel, SkylanderLevels.GetMaxLevel(game));
        Assert.Equal(expectedExperience, SkylanderLevels.GetMaxExperience(game));
        Assert.Equal(expectedEarlyFigureExperience, SkylanderLevels.GetMaxExperience(game, SkylanderLevels.EarlyFigureGiantsExperienceCap));
        Assert.Equal(expectedLevel, SkylanderLevels.GetLevel(expectedExperience));
        Assert.Equal(expectedLevel, SkylanderLevels.GetLevel(expectedEarlyFigureExperience, SkylanderLevels.EarlyFigureGiantsExperienceCap));
    }

    [Fact]
    public void GetExperience_ReachesTheHighestLevelOfEveryFigure()
    {
        Assert.Equal(197500u, SkylanderLevels.GetExperience(SkylanderLevels.MaxLevel));
        Assert.Equal(199535u, SkylanderLevels.GetExperience(SkylanderLevels.MaxLevel, SkylanderLevels.EarlyFigureGiantsExperienceCap));
    }

    [Fact]
    public void GetLevel_IsMonotonicallyNonDecreasing_AcrossEveryLevelBoundary()
    {
        // Arrange: guards against a lower threshold appearing after a higher one, making a level unreachable.
        var previousLevel = 0;

        // Act & Assert
        for (uint experience = 0; experience <= SkylanderLevels.GetExperience(SkylanderLevels.MaxLevel); experience += 500)
        {
            var level = SkylanderLevels.GetLevel(experience);
            Assert.True(level >= previousLevel, $"Level regressed from {previousLevel} to {level} at experience={experience}");
            previousLevel = level;
        }

        Assert.Equal(SkylanderLevels.MaxLevel, previousLevel);
    }

    [Fact]
    public void GetLevel_EveryLevelFromOneToMaxIsReachable()
    {
        // Arrange
        var seenLevels = new HashSet<int>();

        // Act
        for (uint experience = 0; experience <= SkylanderLevels.GetExperience(SkylanderLevels.MaxLevel); experience += 100)
            seenLevels.Add(SkylanderLevels.GetLevel(experience));

        // Assert
        for (var level = 1; level <= SkylanderLevels.MaxLevel; level++)
            Assert.Contains(level, seenLevels);
    }
}
