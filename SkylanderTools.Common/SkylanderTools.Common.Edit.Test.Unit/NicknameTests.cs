using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class NicknameTests
{
    [Fact]
    public void RoundTrip_PreservesNickname_UpToNewSixteenCharacterCapacity()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "SixteenCharsLng!"; // exactly 16 chars = 32 bytes, the new full capacity

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal("SixteenCharsLng!", roundTripped.Nickname);
    }

    [Fact]
    public void RoundTrip_PreservesNickname_ShortValue()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "Spyro";

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal("Spyro", roundTripped.Nickname);
    }

    [Fact]
    public void RoundTrip_NullNickname_StaysNull()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = null;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Null(roundTripped.Nickname);
    }

    [Fact]
    public void RoundTrip_PreservesNickname_ExactlyEightCharacters()
    {
        // Arrange: exactly fills the first half, leaving the second half entirely zero.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "hot test";

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal("hot test", roundTripped.Nickname);
    }

    [Fact]
    public void WriteNickname_UsesTheSecondHalf_ForCharactersBeyondEight()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "12345678MIDDLE12"; // chars 8-15 occupy the second half at NicknameSecondHalfOffset

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal("12345678MIDDLE12", roundTripped.Nickname);
    }

    [Fact]
    public void WriteNickname_NeverTouchesTheTrailerBlock_BetweenTheTwoHalves()
    {
        // Arrange: sectionBase+0x30..+0x3F is the unwritable trailer block between the two halves.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "SixteenCharsLng!"; // full 16 characters, spans both halves

        // Act
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        SkylanderTools.Common.Edit.Crypto.SkyFileCrypto.Decrypt(serialized);

        // Assert
        const int trailerOffset = SkyFileTestHelper.SectionABase + 0x30;
        Assert.Equal(0x7f, serialized[trailerOffset + 6]);
        Assert.Equal(0x0f, serialized[trailerOffset + 7]);
        Assert.Equal(0x08, serialized[trailerOffset + 8]);
        Assert.Equal(0x69, serialized[trailerOffset + 9]);
    }

    [Fact]
    public void ReadNickname_StopsAtFirstTerminator_IgnoringStaleGarbageInSecondHalf()
    {
        // Arrange: defensive read-side check - a dump from elsewhere could carry stale bytes past a terminator.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "hot test"; // exactly 8 chars - fills the first half exactly

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.NicknameSecondHalfOffset + 2] = 0x41;
            data[SkyFileTestHelper.NicknameSecondHalfOffset + 3] = 0x00;
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal("hot test", roundTripped.Nickname);
    }

    [Fact]
    public void WriteNickname_ClearsTrailingBytes_WhenShortenedWithinFirstHalf()
    {
        // Arrange: regression test - shortening "testred" to "test" must not leave "red" behind
        // past the new terminator, which a real console rendered as garbled trailing characters.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "testred";
        var loaded = (SkylanderFile)serializer.Deserialize(serializer.Serialize(file, SkyFileFormat.NFC));
        loaded.Nickname = "test";

        // Act
        var resaved = serializer.Serialize(loaded, SkyFileFormat.NFC);
        SkylanderTools.Common.Edit.Crypto.SkyFileCrypto.Decrypt(resaved);

        // Assert
        for (var i = 8; i < 16; i++)
            Assert.Equal(0, resaved[SkyFileTestHelper.NicknameFirstHalfOffset + i]);
    }

    [Fact]
    public void WriteNickname_ClearsTrailingBytes_WhenShortenedBackOutOfTheSecondHalf()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "hot test1234"; // 12 chars - reaches into the second half
        var loaded = (SkylanderFile)serializer.Deserialize(serializer.Serialize(file, SkyFileFormat.NFC));
        loaded.Nickname = "hot test"; // shortened back to exactly the first half

        // Act
        var resaved = serializer.Serialize(loaded, SkyFileFormat.NFC);
        SkylanderTools.Common.Edit.Crypto.SkyFileCrypto.Decrypt(resaved);

        // Assert
        for (var i = 0; i < 16; i++)
            Assert.Equal(0, resaved[SkyFileTestHelper.NicknameSecondHalfOffset + i]);
    }

    [Fact]
    public void WriteNickname_ClearsBothHalves_WhenSetToNull()
    {
        // Arrange: leftover bytes would display as a blank nickname in-game instead of falling back
        // to the built-in display name.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "hot test1234ABCD"; // 16 chars - uses both halves fully
        var loaded = (SkylanderFile)serializer.Deserialize(serializer.Serialize(file, SkyFileFormat.NFC));
        loaded.Nickname = null;

        // Act
        var resaved = serializer.Serialize(loaded, SkyFileFormat.NFC);
        SkylanderTools.Common.Edit.Crypto.SkyFileCrypto.Decrypt(resaved);

        // Assert
        for (var i = 0; i < 16; i++)
        {
            Assert.Equal(0, resaved[SkyFileTestHelper.NicknameFirstHalfOffset + i]);
            Assert.Equal(0, resaved[SkyFileTestHelper.NicknameSecondHalfOffset + i]);
        }
    }
}
