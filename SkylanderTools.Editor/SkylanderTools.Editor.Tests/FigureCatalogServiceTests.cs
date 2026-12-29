using SkylanderTools.Editor.Service.FigureCatalogServ;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class FigureCatalogServiceTests
{
    [Theory]
    [InlineData(16, 0x1801, "Series 2 Spyro", "Fireslam!")]
    [InlineData(16, 0x2C02, "Dark Mega Ram Spyro", "Head Start!")]
    [InlineData(14, 0x1801, "Series 2 Gill Grunt", "Anchor's Away!")]
    [InlineData(14, 0x2805, "Anchors Away Gill Grunt", "Anchor Management!")]
    [InlineData(14, 0x3809, "Tidal Wave Gill Grunt", "Ride the Leviathan!")]
    [InlineData(16, 0x0000, "Spyro", null)]
    [InlineData(14, 0x3810, "Eon's Elite Gill Grunt", null)]
    [InlineData(15, 0x4810, "Eon's Elite Slam Bam", null)]
    [InlineData(9, 0x1206, "LightCore Eruptor", null)]
    [InlineData(505, 0x3000, "Terrabite", null)]
    public void WowPow_BelongsToTheYearOfTheNewPose(ushort characterId, ushort variant, string name, string? wowPow)
    {
        var entry = TestFigures.Repository.FindEntry(characterId, variant);

        Assert.Equal(name, entry?.DisplayName);
        Assert.Equal(wowPow, TestFigures.Catalog.GetUpgradeTree(entry).WowPow?.Name);
    }

    [Fact]
    public void WowPow_HasADescriptionLikeEveryOtherUpgrade()
        => Assert.Equal("While flying, press Attack 2 to shoot fireballs and perform a flaming slam.",
            TestFigures.Catalog.GetUpgradeTree(TestFigures.Repository.FindEntry(TestFigures.Spyro, 0x1801)).WowPow?.Description);

    [Fact]
    public void Upgrades_HaveNumbersIfTheirNamesAreNotKnown()
        => Assert.Equal(new UpgradeInfo("Upgrade 1"), TestFigures.Catalog.GetUpgradeTree(entry: null).Base[0]);
}
