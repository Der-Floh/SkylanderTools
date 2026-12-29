using SkylanderTools.Common.Portal.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalResponseParserTests
{
    private static byte[] StatusResponse(byte stateByte, params byte[] presence)
    {
        var response = new byte[33];
        response[1] = stateByte;
        presence.CopyTo(response, 2);
        return response;
    }

    [Theory]
    [InlineData(0x53, (int)PortalState.Normal)]
    [InlineData(0x5A, (int)PortalState.Asleep)]
    [InlineData(0x51, (int)PortalState.Unknown)] // 0x51 is a block-query reply opcode, NOT a status
    [InlineData(0x57, (int)PortalState.Unknown)] // 0x57 is a write reply
    [InlineData(0xFF, (int)PortalState.Unknown)]
    public void ParseStatus_MapsStateByte(byte stateByte, int expectedState)
    {
        // Act
        var status = PortalResponseParser.ParseStatus(StatusResponse(stateByte, 0x00));

        // Assert
        Assert.Equal((PortalState)expectedState, status.State);
    }

    [Fact]
    public void ParseStatus_ReadsThePresenceOfAllSlots()
    {
        // Act
        var status = PortalResponseParser.ParseStatus(StatusResponse(0x53, 0x0B, 0x01, 0x00, 0x40));

        // Assert
        Assert.Equal(new PortalPresence(0x4000_010B), status.Presence);
    }

    [Fact]
    public void ParseStatus_TooShort_ReturnsUnknown()
    {
        // Act
        var status = PortalResponseParser.ParseStatus([0x00, 0x53, 0x01, 0x00]);

        // Assert
        Assert.Equal(PortalState.Unknown, status.State);
    }

    private static byte[] ReadBlockResponse(int slotZeroBased, int pageIndex, byte[] payload)
    {
        var response = new byte[33];
        response[1] = 0x51;
        response[2] = (byte)(slotZeroBased + 0x10);
        response[3] = (byte)pageIndex;
        Array.Copy(payload, 0, response, 4, 16);
        return response;
    }

    [Fact]
    public void TryParseReadBlock_ValidResponse_ReturnsPayload()
    {
        // Arrange
        var payload = Enumerable.Range(1, 16).Select(i => (byte)i).ToArray();
        var response = ReadBlockResponse(slotZeroBased: 0, pageIndex: 3, payload);

        // Act
        var success = PortalResponseParser.TryParseReadBlock(response, slotZeroBased: 0, pageIndex: 3, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(payload, result);
    }

    [Fact]
    public void TryParseReadBlock_PageZero_StillExpectsPlusTenInResponse()
    {
        // Arrange: the request for page 0 uses +0x20, but the response always echoes +0x10 - this
        // is the documented asymmetry, not a bug.
        var payload = new byte[16];
        var response = ReadBlockResponse(slotZeroBased: 0, pageIndex: 0, payload);

        // Act
        var success = PortalResponseParser.TryParseReadBlock(response, slotZeroBased: 0, pageIndex: 0, out _);

        // Assert
        Assert.True(success);
    }

    [Fact]
    public void TryParseReadBlock_MismatchedPage_Fails()
    {
        // Arrange
        var response = ReadBlockResponse(slotZeroBased: 0, pageIndex: 3, new byte[16]);

        // Act
        var success = PortalResponseParser.TryParseReadBlock(response, slotZeroBased: 0, pageIndex: 4, out _);

        // Assert
        Assert.False(success);
    }

    [Fact]
    public void TryParseReadBlock_MismatchedSlot_Fails()
    {
        // Arrange
        var response = ReadBlockResponse(slotZeroBased: 0, pageIndex: 3, new byte[16]);

        // Act
        var success = PortalResponseParser.TryParseReadBlock(response, slotZeroBased: 1, pageIndex: 3, out _);

        // Assert
        Assert.False(success);
    }

    [Fact]
    public void TryParseReadBlock_TooShort_Fails()
        // Act & Assert
        => Assert.False(PortalResponseParser.TryParseReadBlock(new byte[10], 0, 0, out _));
}
