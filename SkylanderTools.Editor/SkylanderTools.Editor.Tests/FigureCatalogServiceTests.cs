using SkylanderTools.Editor.Service.FigureCatalogServ;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class FigureCatalogServiceTests
{
    [Theory]
    [InlineData(16, 0x1801, "Series 2 Spyro")]
    [InlineData(16, 0x2C02, "Dark Mega Ram Spyro")]
    [InlineData(14, 0x3809, "Tidal Wave Gill Grunt")]
    public void SkylandersThatReturnWithANewPose_HaveAWowPow(ushort characterId, ushort variant, string name)
        => Assert.Equal(ExtraAbility.WowPow, GetExtraAbility(characterId, variant, name));

    [Theory]
    [InlineData(16, 0x0000, "Spyro")]
    [InlineData(16, 0x3810, "Eon's Elite Spyro")]
    [InlineData(15, 0x4810, "Eon's Elite Slam Bam")]
    [InlineData(108, 0x1206, "LightCore Pop Fizz")]
    [InlineData(505, 0x3000, "Terrabite")]
    public void OtherSkylanders_HaveNoWowPow(ushort characterId, ushort variant, string name)
        => Assert.Null(GetExtraAbility(characterId, variant, name));

    private static ExtraAbility? GetExtraAbility(ushort characterId, ushort variant, string name)
    {
        var entry = TestFigures.Repository.FindEntry(characterId, variant);
        Assert.Equal(name, entry?.DisplayName);
        return TestFigures.Catalog.GetUpgradeTreeShape(entry).ExtraAbility;
    }
}
