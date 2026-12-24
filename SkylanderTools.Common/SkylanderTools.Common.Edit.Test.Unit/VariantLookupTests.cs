using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class VariantLookupTests
{
    // CharacterId 3013 has three variants sharing one id: LightCore, Legendary, and base.
    private const ushort GrimCreeperCharacterId = 3013;
    private const ushort LightCoreGrimCreeperVariant = 0x2206;
    private const ushort LegendaryGrimCreeperVariant = 0x2603;

    // Only catalog entry is variantId="0x0000" despite its Variants list containing "Legendary".
    private const ushort LegendarySpyroCharacterId = 416;

    [Fact]
    public void Deserialize_ResolvesLightCoreVariant_NotBaseEntry()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), GrimCreeperCharacterId);
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.VariantOffset), LightCoreGrimCreeperVariant);

        // Act
        var file = serializer.Deserialize(raw);

        // Assert
        Assert.Equal("LightCore Grim Creeper", file.Entry?.DisplayName);
        Assert.Contains("LightCore", file.Entry!.Variants);
    }

    [Fact]
    public void Deserialize_ResolvesLegendaryVariant_NotBaseEntry()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), GrimCreeperCharacterId);
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.VariantOffset), LegendaryGrimCreeperVariant);

        // Act
        var file = serializer.Deserialize(raw);

        // Assert
        Assert.Equal("Legendary LightCore Grim Creeper", file.Entry?.DisplayName);
        Assert.Contains("Legendary", file.Entry!.Variants);
    }

    [Fact]
    public void Deserialize_BaseVariant_ResolvesBaseEntry()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), GrimCreeperCharacterId);
        // Variant left at 0 (0x0000) - the base entry.

        // Act
        var file = serializer.Deserialize(raw);

        // Assert
        Assert.Equal("Grim Creeper", file.Entry?.DisplayName);
        Assert.Empty(file.Entry!.Variants);
    }

    [Fact]
    public void Deserialize_UnmatchedVariant_FallsBackToCharacterIdOnlyEntry()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), LegendarySpyroCharacterId);
        // No exact catalog match - must still resolve via fallback, not null.
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.VariantOffset), 0x1234);

        // Act
        var file = serializer.Deserialize(raw);

        // Assert
        Assert.Equal("Legendary Spyro", file.Entry?.DisplayName);
    }
}
