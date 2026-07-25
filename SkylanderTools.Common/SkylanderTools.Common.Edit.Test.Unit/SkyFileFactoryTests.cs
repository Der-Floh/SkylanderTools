using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileFactoryTests
{
    [Fact]
    public void CreateSkylander_SetsCharacterIdAndVariant()
    {
        // Arrange
        var factory = new SkyFileFactory(SkyFileTestHelper.CreateRepository());

        // Act
        var file = factory.CreateSkylander(characterId: 100, variant: 7);

        // Assert
        Assert.Equal((ushort)100, file.CharacterId);
        Assert.Equal((ushort)7, file.Variant);
    }

    [Fact]
    public void CreateVehicle_SetsCharacterIdAndVariant()
    {
        // Arrange
        var factory = new SkyFileFactory(SkyFileTestHelper.CreateRepository());

        // Act
        var file = factory.CreateVehicle(characterId: 200, variant: 3);

        // Assert
        Assert.Equal((ushort)200, file.CharacterId);
        Assert.Equal((ushort)3, file.Variant);
    }

    [Fact]
    public void CreateItem_SetsCharacterIdAndVariant()
    {
        // Arrange
        var factory = new SkyFileFactory(SkyFileTestHelper.CreateRepository());

        // Act
        var file = factory.CreateItem(characterId: 300, variant: 1);

        // Assert
        Assert.Equal((ushort)300, file.CharacterId);
        Assert.Equal((ushort)1, file.Variant);
    }

    [Fact]
    public void CreateTrap_SetsCharacterIdAndVariant()
    {
        // Arrange
        var factory = new SkyFileFactory(SkyFileTestHelper.CreateRepository());

        // Act
        var file = factory.CreateTrap(characterId: 400, variant: 2);

        // Assert
        Assert.Equal((ushort)400, file.CharacterId);
        Assert.Equal((ushort)2, file.Variant);
    }

    [Theory]
    [InlineData(nameof(SkyFileFactory.CreateSkylander))]
    [InlineData(nameof(SkyFileFactory.CreateVehicle))]
    [InlineData(nameof(SkyFileFactory.CreateItem))]
    [InlineData(nameof(SkyFileFactory.CreateTrap))]
    public void Create_ProducesAFileWithAValidChecksum(string factoryMethodName)
    {
        // Arrange
        var factory = new SkyFileFactory(SkyFileTestHelper.CreateRepository());

        // Act
        var file = factoryMethodName switch
        {
            nameof(SkyFileFactory.CreateSkylander) => (SkyFile)factory.CreateSkylander(1, 0),
            nameof(SkyFileFactory.CreateVehicle) => factory.CreateVehicle(1, 0),
            nameof(SkyFileFactory.CreateItem) => factory.CreateItem(1, 0),
            _ => factory.CreateTrap(1, 0),
        };

        // Assert
        Assert.True(file.IsChecksumValid);
    }

    // A game only recognises a figure whose block-0 identity word is (characterId | variant) + 1;
    // without it the created .sky loads in the editor but is rejected in-game (matches RPCS3's
    // create_skylander). This survives NFC serialization because block 0 is never encrypted.
    [Theory]
    [InlineData((ushort)2, (ushort)0)]
    [InlineData((ushort)100, (ushort)7)]
    [InlineData((ushort)501, (ushort)0x2000)]
    public void CreateSkylander_WritesBlock0IdentityWord(ushort characterId, ushort variant)
    {
        // Arrange
        var repository = SkyFileTestHelper.CreateRepository();
        var factory = new SkyFileFactory(repository);
        var serializer = new SkyFileSerializer(repository);

        // Act
        var file = factory.CreateSkylander(characterId, variant);
        var bytes = serializer.Serialize(file, SkyFileFormat.NFC);

        // Assert
        var expected = (ushort)((characterId | variant) + 1);
        Assert.Equal(expected, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(0)));
    }
}
