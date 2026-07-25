using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class PlayedTimestampsAndTimeOnPortalTests
{
    [Fact]
    public void RoundTrip_PreservesLastPlayed_IndependentlyOfFirstPlayed()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.LastPlayed = new DateTime(2019, 11, 3, 14, 27, 0);
        file.FirstPlayed = new DateTime(2013, 10, 18, 9, 5, 0);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(file.LastPlayed, roundTripped.LastPlayed);
        Assert.Equal(file.FirstPlayed, roundTripped.FirstPlayed);
        Assert.NotEqual(roundTripped.LastPlayed, roundTripped.FirstPlayed);
    }

    [Fact]
    public void RoundTrip_NullLastPlayed_StaysNull()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.LastPlayed = null;
        file.FirstPlayed = new DateTime(2013, 10, 18, 9, 5, 0);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Null(roundTripped.LastPlayed);
        Assert.Equal(file.FirstPlayed, roundTripped.FirstPlayed);
    }

    [Fact]
    public void RoundTrip_PreservesTimeOnPortalSeconds_AndDoesNotDisturbGold()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 12345;
        file.TimeOnPortalSeconds = 54321;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)12345, roundTripped.Gold);
        Assert.Equal((ushort)54321, roundTripped.TimeOnPortalSeconds);
    }

    [Fact]
    public void RoundTrip_TimeOnPortalSeconds_MaxValue()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.TimeOnPortalSeconds = ushort.MaxValue;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(ushort.MaxValue, roundTripped.TimeOnPortalSeconds);
    }

    [Fact]
    public void ReadFirstPlayed_InvalidCalendarDate_ReturnsNullInsteadOfThrowing()
    {
        // Arrange: day 30 doesn't exist in February - ReadPlayedTimestamp must catch this, not throw.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.FirstPlayed = new DateTime(2020, 1, 1);

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.SectionABase + 0x62] = 30; // day
            data[SkyFileTestHelper.SectionABase + 0x63] = 2;  // month = February
        });
        var roundTripped = (Core.Data.Figures.SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Null(roundTripped.FirstPlayed);
    }
}
