using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ImaginatorLevelsTests
{
    [Theory]
    [InlineData(0u, 1)]
    [InlineData(1000u, 2)]
    [InlineData(197499u, 19)]
    [InlineData(197500u, 20)]
    [InlineData(219999u, 20)]
    [InlineData(220000u, 21)]
    [InlineData(400000u, 30)]
    [InlineData(1400000u, 80)]
    [InlineData(1434377u, 80)]
    [InlineData(uint.MaxValue, 80)]
    public void GetLevel_MatchesTheGame(uint experience, int expectedLevel)
        => Assert.Equal(expectedLevel, ImaginatorLevels.GetLevel(experience));

    [Fact]
    public void GetExperience_IsExactlyWhereTheLevelBegins()
    {
        for (var level = 2; level <= ImaginatorLevels.MaxLevel; level++)
        {
            var experience = ImaginatorLevels.GetExperience(level);
            Assert.Equal(level, ImaginatorLevels.GetLevel(experience));
            Assert.Equal(level - 1, ImaginatorLevels.GetLevel(experience - 1));
        }
    }
}
