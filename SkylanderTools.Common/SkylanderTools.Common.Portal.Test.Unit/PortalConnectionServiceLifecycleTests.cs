using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Test.Unit.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

// PollLoopAsync runs its first PollOnce() synchronously, before its first `await Task.Delay(...)`,
// so Start() deterministically performs exactly one poll tick before returning - no real waiting needed.
public class PortalConnectionServiceLifecycleTests
{
    [Fact]
    public void Start_PerformsOnePollTickSynchronously()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false };
        var service = new PortalConnectionService(protocol);

        // Act
        service.Start();
        service.Stop();

        // Assert
        Assert.Contains(nameof(FakePortalProtocolClient.Connect), protocol.Calls);
    }

    [Fact]
    public void Start_CalledTwice_DoesNotStartASecondLoop()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false };
        var service = new PortalConnectionService(protocol);
        service.Start();
        var callsAfterFirstStart = protocol.Calls.Count(c => c == nameof(FakePortalProtocolClient.Connect));

        // Act
        service.Start();
        service.Stop();

        // Assert: a second loop would have added another synchronous Connect() call.
        Assert.Equal(callsAfterFirstStart, protocol.Calls.Count(c => c == nameof(FakePortalProtocolClient.Connect)));
    }

    [Fact]
    public void Stop_DisconnectsAndReportsNotConnected()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = true };
        var service = new PortalConnectionService(protocol);
        var connectionStates = new List<bool>();
        service.ConnectionChanged += (_, connected) => connectionStates.Add(connected);
        service.Start();

        // Act
        service.Stop();

        // Assert
        Assert.False(service.IsConnected);
        Assert.Contains(nameof(FakePortalProtocolClient.Disconnect), protocol.Calls);
        Assert.Contains(false, connectionStates);
    }

    [Fact]
    public void Stop_NeverStarted_DoesNotThrow()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        var service = new PortalConnectionService(protocol);

        // Act & Assert
        service.Stop();
        Assert.False(service.IsConnected);
    }

    [Fact]
    public void Stop_CalledTwice_DoesNotThrow()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        var service = new PortalConnectionService(protocol);
        service.Start();
        service.Stop();

        // Act & Assert
        service.Stop();
    }

    [Fact]
    public void Dispose_StopsTheLoopAndDisposesTheProtocol()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        var service = new PortalConnectionService(protocol);
        service.Start();

        // Act
        service.Dispose();

        // Assert
        Assert.Contains(nameof(FakePortalProtocolClient.Disconnect), protocol.Calls);
        Assert.Contains(nameof(FakePortalProtocolClient.Dispose), protocol.Calls);
    }

    [Fact]
    public async Task WriteCurrentFigureAsync_ProtocolThrows_PropagatesTheException()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { TryWriteFullDumpThrows = new PortalIOException("Simulated write failure.") };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        var service = new PortalConnectionService(protocol);
        service.PollOnce();

        // Act & Assert
        await Assert.ThrowsAsync<PortalIOException>(() => service.WriteCurrentFigureAsync(new byte[1024]));
    }

    [Fact]
    public async Task WriteCurrentFigureAsync_ProtocolReturnsFailure_ReturnsTheSameFailureResult()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { TryWriteFullDumpResult = new PortalWriteResult(false, "verify failed") };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        var service = new PortalConnectionService(protocol);
        service.PollOnce();

        // Act
        var result = await service.WriteCurrentFigureAsync(new byte[1024]);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("verify failed", result.FailureReason);
    }

    [Fact]
    public void PublicConstructor_WithARealTransport_DetectsAFigureEndToEnd()
    {
        // Arrange: exercises the public (transports, logger) constructor overload - every other test
        // in this project uses the internal (IPortalProtocolClient) overload directly.
        var device = new SimulatedPortalDevice();
        device.Data[0] = 0x42;
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true, Responder = device.HandleWrite };
        transport.EnqueueRead([0x00, 0x53, 0x01, 0x00]); // status: normal, slot 0 present
        var service = new PortalConnectionService([transport]);
        byte[]? lastDump = null;
        service.FigureChanged += (_, e) => lastDump = e.Dump;

        // Act
        service.PollOnce();

        // Assert
        Assert.True(service.IsConnected);
        Assert.NotNull(lastDump);
        Assert.Equal(0x42, lastDump![0]);
    }

    [Fact]
    public void IsSupported_NoTransportsRegistered_IsFalse()
    {
        // Arrange & Act: the browser build registers zero USB transports.
        var service = new PortalConnectionService([]);

        // Assert
        Assert.False(service.IsSupported);
    }

    [Fact]
    public void IsSupported_AtLeastOneTransportRegistered_IsTrue()
    {
        // Arrange & Act
        var service = new PortalConnectionService([new FakePortalDeviceTransport()]);

        // Assert
        Assert.True(service.IsSupported);
    }
}
