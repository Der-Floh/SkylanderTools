using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ExperienceTests
{
    [Fact]
    public void RoundTrip_PreservesExperience_AtTheLimitOfTheFirstSlot()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Experience = 33000;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(33000u, roundTripped.Experience);
    }

    [Fact]
    public void RoundTrip_PreservesExperience_AcrossAllSlots()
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
    public void ReadExperience_IncludesTheThirdByteOfTheFirstSlot()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Experience = 100;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutate(serializer, file, area =>
        {
            // 0x010064 (65636) - only representable if the third byte is honored.
            area[0x00] = 0x64;
            area[0x01] = 0x00;
            area[0x02] = 0x01;
        });
        var roundTripped = (Core.Data.Figures.SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal(65636u, roundTripped.Experience);
    }

    [Theory]
    [InlineData((ushort)0x0000, 33000u, 65535u, 21465u)] // Spyro's Adventure
    [InlineData((ushort)0x1801, 33000u, 65535u, 21465u)] // Giants
    [InlineData((ushort)0x2000, 33000u, 63500u, 23500u)] // SWAP Force
    [InlineData((ushort)0x5404, 33000u, 63500u, 23500u)] // Imaginators
    public void WriteExperience_FillsTheSlotsUpToTheCapOfTheFigure(ushort variant, uint first, uint second, uint third)
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer, variant);
        file.Experience = 120000;

        // Act
        var area = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(serializer.Serialize(file)));

        // Assert
        Assert.Equal(first, area.ReadUInt24(0x00));
        Assert.Equal(second, area.ReadUInt16(0x73));
        Assert.Equal(third, area.ReadUInt32(0x78));
    }

    [Fact]
    public void Serialize_UnchangedExperience_KeepsTheSplitOfTheGame()
    {
        // Arrange: games may leave a slot below its cap.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Experience = 40000;
        var mutated = SkyFileTestHelper.SerializeThenMutate(serializer, file, area =>
        {
            area.WriteUInt24(0x00, 30000);
            area.WriteUInt16(0x73, 10000);
        });
        var reloaded = (Core.Data.Figures.SkylanderFile)serializer.Deserialize(mutated);
        reloaded.Gold = 1;

        // Act
        var resaved = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(serializer.Serialize(reloaded)));

        // Assert
        Assert.Equal(40000u, reloaded.Experience);
        Assert.Equal(30000u, resaved.ReadUInt24(0x00));
        Assert.Equal((ushort)10000, resaved.ReadUInt16(0x73));
    }
}
