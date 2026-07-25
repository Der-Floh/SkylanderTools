using System.Text;

using SkylanderTools.Common.Edit.Crypto;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileCrcTests
{
    [Fact]
    public void Compute_KnownVector_MatchesCrc16CcittFalseCheckValue()
    {
        // Arrange: the standard CRC-16/CCITT-FALSE check value for ASCII "123456789" is 0x29B1.
        var data = Encoding.ASCII.GetBytes("123456789");

        // Act
        var crc = SkyFileCrc.Compute(data);

        // Assert
        Assert.Equal((ushort)0x29B1, crc);
    }

    [Fact]
    public void Compute_EmptyInput_ReturnsInitialValue()
    {
        // Arrange
        var data = Array.Empty<byte>();

        // Act
        var crc = SkyFileCrc.Compute(data);

        // Assert
        Assert.Equal((ushort)0xFFFF, crc);
    }

    [Fact]
    public void VerifyHeader_MatchingStoredChecksum_ReturnsTrue()
    {
        // Arrange
        var data = new byte[0x20];
        var headerCrc = SkyFileCrc.ComputeHeader(data);
        data[0x1E] = (byte)headerCrc;
        data[0x1F] = (byte)(headerCrc >> 8);

        // Act
        var isValid = SkyFileCrc.VerifyHeader(data);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void VerifyHeader_MismatchedStoredChecksum_ReturnsFalse()
    {
        // Arrange
        var data = new byte[0x20];
        data[0x1E] = 0xAB;
        data[0x1F] = 0xCD;

        // Act
        var isValid = SkyFileCrc.VerifyHeader(data);

        // Assert
        Assert.False(isValid);
    }
}
