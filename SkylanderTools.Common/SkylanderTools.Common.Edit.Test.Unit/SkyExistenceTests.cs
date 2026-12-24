using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Edit.Service;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyExistenceTests
{
    private const ushort NormalCharacterId = 100;   // Jet-Vac
    private const ushort DigitalCharacterId = 3440;    // Chef Pepper Jack (in-game-only Superchargers racer)

    [Theory]
    [InlineData(SkyExistence.Normal, true)]
    [InlineData(SkyExistence.Physical, false)]
    [InlineData(SkyExistence.Prototype, false)]
    [InlineData(SkyExistence.Digital, false)]
    [InlineData(SkyExistence.Placeholder, false)]
    public void IsPlayable_IsTrueOnlyForNormal(SkyExistence existence, bool expected)
        => Assert.Equal(expected, existence.IsPlayable);

    [Fact]
    public void CatalogEntry_DefaultsToNormal_WhenExistenceOmitted()
    {
        var entry = SkyFileTestHelper.CreateRepository().FindEntry(NormalCharacterId);

        Assert.NotNull(entry);
        Assert.Equal(SkyExistence.Normal, entry!.Existence);
    }

    [Fact]
    public void CatalogEntry_ReadsDigitalExistence_FromDatabase()
    {
        var entry = SkyFileTestHelper.CreateRepository().FindEntry(DigitalCharacterId);

        Assert.NotNull(entry);
        Assert.Equal(SkyExistence.Digital, entry!.Existence);
        Assert.False(entry.Existence.IsPlayable);
    }

    [Fact]
    public void SkyFile_ExposesEntryExistenceAndPlayability()
    {
        var serializer = SkyFileTestHelper.CreateSerializer();

        Assert.True(Deserialize(serializer, NormalCharacterId).IsPlayable);
        Assert.False(Deserialize(serializer, DigitalCharacterId).IsPlayable);
        Assert.Equal(SkyExistence.Digital, Deserialize(serializer, DigitalCharacterId).Existence);
    }

    private static SkyFile Deserialize(ISkyFileSerializer serializer, ushort characterId)
    {
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), characterId);
        return serializer.Deserialize(raw);
    }
}
