using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileSerializerTests
{
    [Fact]
    public void Deserialize_WrongLength_Throws()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var tooShort = new byte[SkyFile.FileSize - 1];

        // Act & Assert
        Assert.Throws<InvalidDataException>(() => serializer.Deserialize(tooShort));
    }

    [Fact]
    public void DeserializeStream_ReadsExactlyOneFileAndLeavesTheRestOfTheStream()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 42;
        var bytes = serializer.Serialize(file);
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
        var bytes = serializer.Serialize(file);
        using var stream = new MemoryStream(bytes);

        // Act
        var deserialized = (SkylanderFile)await serializer.DeserializeAsync(stream, TestContext.Current.CancellationToken);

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
        serializer.Serialize(file, stream);

        // Assert
        Assert.Equal(serializer.Serialize(file), stream.ToArray());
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
        await serializer.SerializeAsync(file, stream, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(serializer.Serialize(file), stream.ToArray());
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

        // Assert: gold is readable directly, with no decryption step.
        Assert.Equal((ushort)555, SkyFileTestHelper.FirstArea(plain).ReadUInt16(0x03));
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
