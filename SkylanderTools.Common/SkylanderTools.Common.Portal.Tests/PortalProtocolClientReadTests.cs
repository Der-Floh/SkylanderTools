using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalProtocolClientReadTests
{
    private static byte[] StatusResponse(byte stateByte, byte presenceMask = 0)
    {
        var response = new byte[33];
        response[1] = stateByte;
        response[2] = presenceMask;
        return response;
    }

    [Fact]
    public void Connect_TransportOpenFails_ReturnsFalseWithoutSendingHandshake()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport { OpenSucceeds = false };
        var client = new PortalProtocolClient(transport);

        // Act
        var connected = client.Connect();

        // Assert
        Assert.False(connected);
        Assert.Empty(transport.WrittenReports);
    }

    [Fact]
    public void Connect_TransportOpenSucceeds_SendsWakeThenActivateTenTimesEach()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true };
        var client = new PortalProtocolClient(transport);

        // Act
        var connected = client.Connect();

        // Assert
        Assert.True(connected);
        Assert.Equal(20, transport.WrittenReports.Count);
        Assert.All(transport.WrittenReports.Take(10), r => Assert.Equal(0x52, r[1]));
        Assert.All(transport.WrittenReports.Skip(10).Take(10), r => Assert.Equal(0x41, r[1]));
    }

    [Fact]
    public void IsOpen_DelegatesToTheTransport()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true };
        var client = new PortalProtocolClient(transport);

        // Act & Assert
        Assert.False(client.IsOpen);
        client.Connect();
        Assert.True(client.IsOpen);
    }

    [Fact]
    public void Disconnect_ClosesTheTransport()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true };
        var client = new PortalProtocolClient(transport);
        client.Connect();

        // Act
        client.Disconnect();

        // Assert
        Assert.False(transport.IsOpen);
    }

    [Fact]
    public void Dispose_DisposesTheTransport()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true };
        var client = new PortalProtocolClient(transport);
        client.Connect();

        // Act
        client.Dispose();

        // Assert
        Assert.False(transport.IsOpen);
    }

    [Fact]
    public void SetColor_SendsTenSetColorReports()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        var client = new PortalProtocolClient(transport);

        // Act
        client.SetColor(0x11, 0x22, 0x33);

        // Assert
        Assert.Equal(10, transport.WrittenReports.Count);
        Assert.All(transport.WrittenReports, r =>
        {
            Assert.Equal(0x43, r[1]);
            Assert.Equal(0x11, r[2]);
            Assert.Equal(0x22, r[3]);
            Assert.Equal(0x33, r[4]);
        });
    }

    [Fact]
    public void PollStatus_NoBufferedReports_ReturnsUnknown()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        var client = new PortalProtocolClient(transport);

        // Act
        var status = client.PollStatus();

        // Assert
        Assert.Equal(PortalState.Unknown, status.State);
    }

    [Fact]
    public void PollStatus_MultipleBufferedReports_ReturnsTheNewestOne()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        transport.EnqueueRead(StatusResponse(0x53, presenceMask: 0x01)); // stale
        transport.EnqueueRead(StatusResponse(0x53, presenceMask: 0x00)); // newest
        var client = new PortalProtocolClient(transport);

        // Act
        var status = client.PollStatus();

        // Assert
        Assert.Equal(PortalState.Normal, status.State);
        Assert.Equal(new PortalPresence(0x00), status.Presence);
    }

    [Theory]
    [InlineData(0x02, 0x01, 0x03)] // taken off, then present again
    [InlineData(0x03, 0x01, 0x03)] // just added
    [InlineData(0x02, 0x00, 0x02)] // taken off
    public void PollStatus_MultipleBufferedReports_KeepsTheChangeMarks(byte older, byte newer, byte expected)
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        transport.EnqueueRead(StatusResponse(0x53, older));
        transport.EnqueueRead(StatusResponse(0x53, newer));
        var client = new PortalProtocolClient(transport);

        // Act
        var status = client.PollStatus();

        // Assert
        Assert.Equal(new PortalPresence(expected), status.Presence);
    }

    [Fact]
    public void PollStatus_LeftoverCommandRepliesInterspersed_SkipsThemAndKeepsTheLatestRealStatus()
    {
        // Arrange
        var transport = new FakePortalDeviceTransport();
        transport.EnqueueRead(StatusResponse(0x53, presenceMask: 0x01)); // real status
        transport.EnqueueRead([0x00, 0x51, 0x10, 0x00]); // leftover block-query reply, parses to Unknown
        var client = new PortalProtocolClient(transport);

        // Act
        var status = client.PollStatus();

        // Assert
        Assert.Equal(PortalState.Normal, status.State);
        Assert.Equal(new PortalPresence(0x01), status.Presence);
    }

    [Fact]
    public void ReadDump_ValidResponses_ConcatenatesAllSixtyFourPages()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        for (var i = 0; i < device.Data.Length; i++)
            device.Data[i] = (byte)(i % 256);
        var transport = new FakePortalDeviceTransport { Responder = device.HandleWrite };
        var client = new PortalProtocolClient(transport);

        // Act
        var header = client.ReadHeader(slotZeroBased: 0)!;
        var dump = client.ReadDump(slotZeroBased: 0, header);

        // Assert
        Assert.Equal(device.Data.Take(32), header);
        Assert.Equal(device.Data, dump);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(63)]
    public void ReadDump_FigureSwappedInBetween_Throws(int swappedAfterReads)
    {
        // Arrange
        var device = new SimulatedPortalDevice { SwappedAfterReads = swappedAfterReads, NextFigure = [.. Enumerable.Repeat((byte)0xEE, 1024)] };
        var client = new PortalProtocolClient(new FakePortalDeviceTransport { Responder = device.HandleWrite });
        var header = client.ReadHeader(slotZeroBased: 0)!;

        // Act & Assert
        Assert.Throws<PortalIOException>(() => client.ReadDump(slotZeroBased: 0, header));
    }

    [Fact]
    public void ReadDump_APageNeverReplies_Throws()
    {
        // Arrange: no Responder configured, so every read request goes unanswered.
        var transport = new FakePortalDeviceTransport();
        var client = new PortalProtocolClient(transport);

        // Act & Assert
        Assert.Throws<PortalIOException>(() => client.ReadDump(slotZeroBased: 0, new byte[32]));
    }

    [Fact]
    public void ReadHeader_FigureIsNotReadyYet_GivesUpSoon()
    {
        // Arrange
        var transport = new StreamingPortalDeviceTransport(_ => null);

        // Act
        var header = new PortalProtocolClient(transport).ReadHeader(slotZeroBased: 0);

        // Assert
        Assert.Null(header);
        Assert.InRange(transport.ReportCount, 1, 20);
    }

    [Fact]
    public void ReadBlock_PortalDropsARequest_AsksAgainSoon()
    {
        // Arrange
        var device = new SimulatedPortalDevice();
        var requests = 0;
        var transport = new StreamingPortalDeviceTransport(report => ++requests == 1 ? null : device.HandleWrite(report));

        // Act
        var block = new PortalProtocolClient(transport).ReadBlock(slotZeroBased: 0, pageIndex: 5);

        // Assert
        Assert.NotNull(block);
        Assert.Equal(2, requests);
        Assert.InRange(transport.ReportCount, 1, 10);
    }
}
