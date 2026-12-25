using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Format.Codecs;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

/// <summary>Fills the save data with random bytes. Whatever a figure holds, saving it without edits must not
/// change a single one, even if the app has no idea what they mean.</summary>
public class RandomSaveDataTests
{
    private const ushort SpyroCharacterId = 16;
    private const int ExtensionEnd = 0xB0;
    private const int ExtensionMarkerOffset = 0x16;

    private readonly ISkyFileSerializer _serializer = SkyFileTestHelper.CreateSerializer();

    [Theory]
    [InlineData(SpyroCharacterId)]
    [InlineData(SkyFileTestHelper.VehicleCharacterId)]
    [InlineData(SkyFileTestHelper.TrapCharacterId)]
    [InlineData(SkyFileTestHelper.CreationCrystalCharacterId)]
    public void UneditedFigure_StaysByteIdentical(ushort characterId)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            // Arrange
            var dump = CreateRandomFigure(characterId, new Random(seed));

            // Act
            var file = _serializer.Deserialize(dump);
            var saved = _serializer.Serialize(file);

            // Assert
            Assert.True(file.IsChecksumValid, $"Figure {seed} has wrong checksums.");
            Assert.True(dump.SequenceEqual(saved), $"Figure {seed} changed.");
        }
    }

    private byte[] CreateRandomFigure(ushort characterId, Random random)
    {
        var blank = SkyFileHeader.BuildBlankDump(characterId, variant: 0);
        var layout = FigureCodecs.For(_serializer.Deserialize(blank)).Layout!;

        var content = new byte[layout.HasExtension ? ExtensionEnd : layout.MainLength];
        random.NextBytes(content);
        content[ExtensionMarkerOffset] |= 1;

        var area = SaveArea.First(blank);
        area.WriteBytes(0, content);
        SkyFileTestHelper.UpdateChecksums(area, layout);
        return SkyFileTestHelper.EncryptArea(blank, area, content.Length);
    }
}
