using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileFactoryTests
{
    private readonly ISkyFileSerializer _serializer = SkyFileTestHelper.CreateSerializer();
    private readonly SkyFileFactory _factory;

    public SkyFileFactoryTests() => _factory = new SkyFileFactory(_serializer);

    [Theory]
    [InlineData((ushort)16, typeof(SkylanderFile))]
    [InlineData((ushort)200, typeof(ItemFile))]
    [InlineData(SkyFileTestHelper.VehicleCharacterId, typeof(VehicleFile))]
    [InlineData(SkyFileTestHelper.TrapCharacterId, typeof(TrapFile))]
    [InlineData(SkyFileTestHelper.CreationCrystalCharacterId, typeof(CreationCrystalFile))]
    public void Create_PicksTheKindOfFigureFromTheCatalog(ushort characterId, Type expectedType)
    {
        // Act
        var file = _factory.Create(characterId, variant: 7);

        // Assert
        Assert.IsType(expectedType, file);
        Assert.Equal(characterId, file.CharacterId);
        Assert.Equal((ushort)7, file.Variant);
        Assert.NotNull(file.Entry);
        Assert.True(file.IsChecksumValid);
    }

    [Fact]
    public void Create_LeavesTheSaveDataBlank_SoThatAGameSetsItUp()
    {
        // Act
        var file = _factory.Create(characterId: 2, variant: 0);
        var dump = _serializer.Serialize(file);

        // Assert
        Assert.True(file.IsUnusedFigure);
        for (var block = 8; block < 64; block++)
        {
            if (block % 4 != 3)
                Assert.All(dump.Skip(block * 16).Take(16), value => Assert.Equal(0, value));
        }
    }

    [Fact]
    public void Create_WritesTheAccessBitsOfEverySector()
    {
        // Act
        var dump = _serializer.Serialize(_factory.Create(characterId: 2, variant: 0));

        // Assert
        Assert.Equal([0x0F, 0x0F, 0x0F, 0x69], dump.Skip(0x36).Take(4));
        for (var sector = 1; sector < 16; sector++)
            Assert.Equal([0x7F, 0x0F, 0x08, 0x69], dump.Skip((sector * 64) + 0x36).Take(4));
    }

    // A game only recognises a figure whose first word is (characterId | variant) + 1; without it the
    // created .sky loads in the editor but is rejected in-game (matches RPCS3's create_skylander).
    [Theory]
    [InlineData((ushort)2, (ushort)0)]
    [InlineData((ushort)100, (ushort)7)]
    [InlineData((ushort)501, (ushort)0x2000)]
    public void Create_WritesTheSerialNumber(ushort characterId, ushort variant)
    {
        // Act
        var dump = _serializer.Serialize(_factory.Create(characterId, variant));

        // Assert
        var expected = (ushort)((characterId | variant) + 1);
        Assert.Equal(expected, BinaryPrimitives.ReadUInt16LittleEndian(dump));
    }

    [Fact]
    public void Create_GivesFiguresOfTheSameKindTheirOwnSerialNumber()
    {
        // Act
        var file = _factory.Create(characterId: 2, variant: 0, serialNumber: 0x1234);
        var dump = _serializer.Serialize(file);

        // Assert
        Assert.Equal(0x1234, BinaryPrimitives.ReadUInt16LittleEndian(dump));
        Assert.True(_serializer.Deserialize(dump).IsChecksumValid);
        Assert.Equal(2, file.CharacterId);
    }
}
