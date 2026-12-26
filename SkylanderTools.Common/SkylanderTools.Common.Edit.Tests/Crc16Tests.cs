using SkylanderTools.Common.Edit.Crypto;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class Crc16Tests
{
    [Fact]
    public void Compute_KnownVector_MatchesCrc16CcittFalseCheckValue()
    {
        // Arrange: the standard CRC-16/CCITT-FALSE check value for ASCII "123456789" is 0x29B1.
        var data = "123456789"u8;

        // Act
        var crc = Crc16.Compute(data);

        // Assert
        Assert.Equal((ushort)0x29B1, crc);
    }

    [Fact]
    public void Compute_EmptyInput_ReturnsInitialValue()
    {
        // Act
        var crc = Crc16.Compute([]);

        // Assert
        Assert.Equal((ushort)0xFFFF, crc);
    }
}
