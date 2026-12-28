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

    [Fact]
    public void FindEntry_DoesNotMistakeAnUnknownVersionForAnother()
        => Assert.Null(SkyFileTestHelper.CreateRepository().FindEntry(15, 0x3811));
}
