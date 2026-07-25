using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileSerializerTests
{
    // A freshly-created figure must ship with no activated save area so the game initialises it on
    // placement; emitting an active-but-empty area (the NFC path) makes games reject the figure.
    [Fact]
    public void SerializeUninitialized_LeavesBothSaveAreasBlank()
    {
        // Arrange
        var repository = SkyFileTestHelper.CreateRepository();
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = new SkyFileFactory(repository).CreateSkylander(characterId: 2, variant: 0);

        // Act
        var blank = serializer.SerializeUninitialized(file);
        var nfc = serializer.Serialize(file, SkyFileFormat.NFC);

        // Assert
        Assert.Equal(0, blank[SkyFileTestHelper.SectionAVersionByte]);
        Assert.Equal(0, blank[SkyFileTestHelper.SectionBVersionByte]);
        Assert.Equal((byte)((2 | 0) + 1), blank[0]); // identity word (block 0 is never encrypted)
        Assert.NotEqual(0, nfc[SkyFileTestHelper.SectionAVersionByte]); // NFC path activates a section
    }

    [Fact]
    public void Deserialize_WrongLength_Throws()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var tooShort = new byte[SkyFile.FileSize - 1];

        // Act & Assert
        Assert.Throws<ArgumentException>(() => serializer.Deserialize(tooShort));
    }

    [Fact]
    public void DeserializeStream_ReadsExactlyOneFileAndLeavesTheRestOfTheStream()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 42;
        var bytes = serializer.Serialize(file, SkyFileFormat.NFC);
        using var stream = new MemoryStream([.. bytes, 0xAA, 0xBB]); // trailing bytes belong to a hypothetical next file

        // Act
        var deserialized = (SkylanderFile)serializer.Deserialize(stream);

        // Assert
        Assert.Equal((ushort)42, deserialized.Gold);
        Assert.Equal(2, stream.Length - stream.Position);
    }

    [Fact]
    public void DeserializeStream_TruncatedStream_Throws()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        using var stream = new MemoryStream(new byte[SkyFile.FileSize - 1]);

        // Act & Assert
        Assert.Throws<EndOfStreamException>(() => serializer.Deserialize(stream));
    }

    [Fact]
    public async Task DeserializeAsyncStream_RoundTripsAFile()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "Async";
        var bytes = serializer.Serialize(file, SkyFileFormat.NFC);
        using var stream = new MemoryStream(bytes);

        // Act
        var deserialized = (SkylanderFile)await serializer.DeserializeAsync(stream);

        // Assert
        Assert.Equal("Async", deserialized.Nickname);
    }

    [Fact]
    public void SerializeStream_WritesTheSameBytesAsSerializeToArray()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 777;
        using var stream = new MemoryStream();

        // Act
        serializer.Serialize(file, stream, SkyFileFormat.NFC);

        // Assert
        Assert.Equal(serializer.Serialize(file, SkyFileFormat.NFC), stream.ToArray());
    }

    [Fact]
    public async Task SerializeAsyncStream_WritesTheSameBytesAsSerializeToArray()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 888;
        using var stream = new MemoryStream();

        // Act
        await serializer.SerializeAsync(file, stream, SkyFileFormat.NFC);

        // Assert
        Assert.Equal(serializer.Serialize(file, SkyFileFormat.NFC), stream.ToArray());
    }

    [Fact]
    public void Serialize_PlainFormat_DoesNotEncryptTheResult()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 555;

        // Act
        var plain = serializer.Serialize(file, SkyFileFormat.Plain);

        // Assert: gold is readable directly, with no decryption step, at its known plaintext offset.
        Assert.Equal(555, plain[SkyFileTestHelper.SectionABase + 3] | (plain[SkyFileTestHelper.SectionABase + 4] << 8));
    }

    [Fact]
    public void Deserialize_UnknownCharacterId_DefaultsToSkylanderType()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var raw = new byte[SkyFile.FileSize];

        // Act
        var file = serializer.Deserialize(raw);

        // Assert
        Assert.IsType<SkylanderFile>(file);
    }
}
