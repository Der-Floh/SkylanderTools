using System.Diagnostics;

using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalConnectionServiceLifecycleTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Start_ReportsTheFirstResult_WithoutWaitingForIt()
    {
        // Arrange: looking for a portal takes long enough to freeze a window that does it itself.
        var finishLooking = new ManualResetEventSlim();
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false, OnConnect = () => finishLooking.Wait(Timeout) };
        var service = new PortalConnectionService(protocol);
        var reported = new TaskCompletionSource<bool>();
        service.ConnectionChanged += (_, connected) => reported.TrySetResult(connected);

        // Act
        service.Start();
        var hasWaited = reported.Task.IsCompleted;
        finishLooking.Set();
        var isConnected = await reported.Task.WaitAsync(Timeout, Token);
        await service.StopAsync();

        // Assert
        Assert.False(hasWaited);
        Assert.False(isConnected);
    }

    [Fact]
    public async Task Start_CalledTwice_DoesNotStartASecondLoop()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false };
        var service = new PortalConnectionService(protocol);

        // Act: one loop polls every 250 ms, so two of them would connect twice as often.
        service.Start();
        service.Start();
        await Task.Delay(100, Token);
        await service.StopAsync();

        // Assert
        Assert.Single(protocol.Calls, call => call == nameof(FakePortalProtocolClient.Connect));
    }

    [Fact]
    public async Task Start_ReadsSeveralFiguresWithoutAPauseInBetween()
    {
        // Arrange
        const int Count = 12;
        var protocol = new FakePortalProtocolClient();
        for (var slot = 0; slot < Count; slot++)
        {
            protocol.Figures[slot] = new byte[1024];
            protocol.EnqueuePresence(0x0055_5555);
        }
        var service = new PortalConnectionService(protocol);
        var allRead = new TaskCompletionSource();
        service.FiguresChanged += (_, e) =>
        {
            if (e.Figures.Count == Count)
                allRead.SetResult();
        };

        // Act
        var stopwatch = Stopwatch.StartNew();
        service.Start();
        await allRead.Task.WaitAsync(Timeout, Token);
        await service.StopAsync();

        // Assert: with the usual pause of 250 ms after every figure it would take almost three seconds.
        Assert.InRange(stopwatch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task StopAsync_ReleasesThePortal_WithoutReportingALostConnection()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = true };
        var service = new PortalConnectionService(protocol);
        var connectionStates = new List<bool>();
        var connected = new TaskCompletionSource();
        service.ConnectionChanged += (_, isConnected) =>
        {
            connectionStates.Add(isConnected);
            connected.TrySetResult();
        };
        service.Start();
        await connected.Task.WaitAsync(Timeout, Token);

        // Act
        await service.StopAsync();

        // Assert
        Assert.False(service.IsConnected);
        Assert.False(protocol.IsOpen);
        Assert.Equal([true], connectionStates);
    }

    [Fact]
    public async Task StartAfterStop_ReportsTheConnectionAgain()
    {
        // Arrange: a repeated attempt without a portal has to be answered again.
        var service = new PortalConnectionService(new FakePortalProtocolClient { ConnectSucceeds = false });
        var reports = 0;
        var reported = new SemaphoreSlim(0);
        service.ConnectionChanged += (_, _) =>
        {
            Interlocked.Increment(ref reports);
            reported.Release();
        };

        // Act
        service.Start();
        Assert.True(await reported.WaitAsync(Timeout, Token));
        await service.StopAsync();
        service.Start();
        Assert.True(await reported.WaitAsync(Timeout, Token));
        await service.StopAsync();

        // Assert
        Assert.Equal(2, reports);
    }

    [Fact]
    public async Task StopAsync_WaitsForARunningWrite()
    {
        // Arrange
        var finishWriting = new ManualResetEventSlim();
        var (service, protocol, figure) = await StartWithFigureAsync(finishWriting);

        // Act
        var write = await StartWriteAsync(service, protocol, figure);
        var stop = service.StopAsync();
        var wasOpenDuringTheWrite = protocol.IsOpen;
        finishWriting.Set();
        var result = await write.WaitAsync(Timeout, Token);
        await stop.WaitAsync(Timeout, Token);

        // Assert
        Assert.True(wasOpenDuringTheWrite);
        Assert.True(result.Success);
        Assert.False(protocol.IsOpen);
    }

    [Fact]
    public async Task Dispose_WhileStopStillWaitsForAWrite_WaitsAsWell()
    {
        // Arrange: saving, switching Portal Mode off and closing the window right away.
        var finishWriting = new ManualResetEventSlim();
        var (service, protocol, figure) = await StartWithFigureAsync(finishWriting);
        var write = await StartWriteAsync(service, protocol, figure);

        // Act
        _ = service.StopAsync();
        var dispose = Task.Run(service.Dispose, Token);
        await Task.Delay(100, Token);
        var wasOpenDuringTheWrite = protocol.IsOpen;
        var wasDisposedDuringTheWrite = protocol.Calls.Contains(nameof(FakePortalProtocolClient.Dispose));
        finishWriting.Set();
        await write.WaitAsync(Timeout, Token);
        await dispose.WaitAsync(Timeout, Token);

        // Assert
        Assert.True(wasOpenDuringTheWrite);
        Assert.False(wasDisposedDuringTheWrite);
        Assert.Contains(nameof(FakePortalProtocolClient.Dispose), protocol.Calls);
    }

    [Fact]
    public async Task StopAsync_NeverStartedOrCalledTwice_DoesNothing()
    {
        // Arrange
        var service = new PortalConnectionService(new FakePortalProtocolClient());

        // Act & Assert
        await service.StopAsync();
        service.Start();
        await service.StopAsync();
        await service.StopAsync();
        Assert.False(service.IsConnected);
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
    public async Task WriteFigureAsync_PortalIsUnplugged_ReturnsAFailure()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { WriteDumpThrows = new PortalIOException("Simulated write failure.") };
        protocol.Figures[0] = new byte[1024];
        protocol.EnqueuePresence(0x01);
        var service = new PortalConnectionService(protocol);
        PortalFigure? figure = null;
        service.FiguresChanged += (_, e) => figure = e.Figures.SingleOrDefault();
        service.PollOnce(Token);

        // Act
        var result = await service.WriteFigureAsync(figure!, new byte[1024], cancellationToken: Token);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("Simulated write failure.", result.FailureReason);
    }

    [Fact]
    public void PublicConstructor_WithARealTransport_DetectsAFigureEndToEnd()
    {
        // Arrange: exercises the public (transports, logger) constructor overload - every other test
        // in this project uses the internal (IPortalProtocolClient) overload directly.
        var device = new SimulatedPortalDevice();
        device.Data[0] = 0x42;
        var transport = new FakePortalDeviceTransport { OpenSucceeds = true, Responder = device.HandleWrite };
        transport.EnqueueRead([0x00, 0x53, 0x01, 0x00, 0x00, 0x00]); // status: normal, slot 0 present
        var service = new PortalConnectionService([transport]);
        byte[]? lastDump = null;
        service.FiguresChanged += (_, e) => lastDump = e.Figures.SingleOrDefault()?.Dump;

        // Act
        service.PollOnce(Token);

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

    private static async Task<(PortalConnectionService Service, FakePortalProtocolClient Protocol, PortalFigure Figure)> StartWithFigureAsync(ManualResetEventSlim finishWriting)
    {
        var protocol = new FakePortalProtocolClient { OnWrite = () => finishWriting.Wait(Timeout) };
        protocol.Figures[0] = new byte[1024];
        protocol.EnqueuePresence(0x01);
        var service = new PortalConnectionService(protocol);
        var figureRead = new TaskCompletionSource<PortalFigure>();
        service.FiguresChanged += (_, e) => e.Figures.ToList().ForEach(figure => figureRead.TrySetResult(figure));
        service.Start();
        return (service, protocol, await figureRead.Task.WaitAsync(Timeout, Token));
    }

    private static async Task<Task<PortalWriteResult>> StartWriteAsync(PortalConnectionService service, FakePortalProtocolClient protocol, PortalFigure figure)
    {
        var write = service.WriteFigureAsync(figure, new byte[1024], cancellationToken: Token);
        while (!protocol.Calls.Contains(nameof(FakePortalProtocolClient.WriteDump)))
            await Task.Delay(5, Token);
        return write;
    }
}
