using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public sealed class SkylanderRepositoryTests
{
    [Theory]
    [InlineData(15, 0x4810, "Eon's Elite Slam Bam")]
    [InlineData(15, 0x3810, "Eon's Elite Slam Bam")]
    [InlineData(15, 0x0000, "Slam Bam")]
    [InlineData(200, 0x2000, "Anvil Rain")]
    public void FindEntry_KnowsFiguresThatWereMadeAgainInAnotherYear(ushort characterId, ushort variant, string expected)
        => Assert.Equal(expected, SkyFileTestHelper.CreateRepository().FindEntry(characterId, variant)?.DisplayName);

    [Theory]
    [InlineData(210, "Biter's Bane")]
    [InlineData(215, "Fire Flower")]
    [InlineData(217, "Oak Eagle")]
    public void FindEntry_KnowsTrapsWithASecondNumber(ushort characterId, string expected)
        => Assert.Equal(expected, SkyFileTestHelper.CreateRepository().FindEntry(characterId, 0x3001)?.DisplayName);

    [Fact]
    public void FindEntry_DoesNotMistakeAnUnknownVersionForAnother()
        => Assert.Null(SkyFileTestHelper.CreateRepository().FindEntry(15, 0x3811));

    [Theory]
    [InlineData(15, 0x3810, "Eon's Elite Slam Bam")]
    [InlineData(15, 0x3811, "Slam Bam")]
    [InlineData(9999, 0x0000, null)]
    public void Identify_KnowsTheCharacterOfAnUnknownVersion(ushort characterId, ushort variant, string? expected)
        => Assert.Equal(expected, SkyFileTestHelper.CreateRepository().Identify(characterId, variant)?.DisplayName);
}
