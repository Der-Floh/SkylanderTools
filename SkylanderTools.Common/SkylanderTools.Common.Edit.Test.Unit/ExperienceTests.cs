using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ExperienceTests
{
    [Fact]
    public void RoundTrip_PreservesExperience_AboveExpASixteenBitLimit()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Experience = 33000; // expALimit

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(33000u, roundTripped.Experience);
    }

    [Fact]
    public void RoundTrip_PreservesExperience_AcrossAllFourBuckets()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();

        foreach (var experience in new uint[] { 0, 1, 32999, 33000, 50000, 96500, 130000, 162035, 300000, 512000 })
        {
            var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
            file.Experience = experience;

            // Act
            var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

            // Assert
            Assert.Equal(experience, roundTripped.Experience);
        }
    }

    [Fact]
    public void ReadExperience_IncludesThirdByteOfExpA()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Experience = 100;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            // expA = 0x010064 (65636) - only representable if the 3rd byte is honored.
            data[SkyFileTestHelper.SectionABase] = 0x64;
            data[SkyFileTestHelper.SectionABase + 1] = 0x00;
            data[SkyFileTestHelper.SectionABase + 2] = 0x01;
        });
        var roundTripped = (Core.Data.Figures.SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal(65636u, roundTripped.Experience);
    }
}
