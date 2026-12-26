using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalConnectionServicePollTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void PollOnce_ConnectFails_StaysDisconnected()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false };
        var service = new PortalConnectionService(protocol);

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsConnected);
    }

    [Fact]
    public void PollOnce_ConnectFailsOnVeryFirstTick_StillRaisesConnectionChangedFalse()
    {
        // Arrange: IsConnected defaults to false, so consumers need this first "not connected" report
        // to detect a portal that was never found, distinct from a later disconnect.
        var protocol = new FakePortalProtocolClient { ConnectSucceeds = false };
        var service = new PortalConnectionService(protocol);
        var connectionStates = new List<bool>();
        service.ConnectionChanged += (_, connected) => connectionStates.Add(connected);

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Equal([false], connectionStates);
    }

    [Fact]
    public void PollOnce_IoFailureWhileFigurePresent_ClearsFigureAndDisconnects()
    {
        // Arrange: a genuine I/O failure must clear a stale figure via the same "figure gone" event
        // as a normal removal, not just disconnect silently.
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        var service = new PortalConnectionService(protocol);
        PortalFigureChangedEventArgs? lastArgs = null;
        service.FigureChanged += (_, e) => lastArgs = e;
        service.PollOnce(Token); // figure detected and read
        Assert.True(service.IsFigurePresent);

        // Act
        protocol.PollStatusThrows = new PortalIOException("Simulated: device unplugged.");
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsConnected);
        Assert.False(service.IsFigurePresent);
        Assert.NotNull(lastArgs);
        Assert.Null(lastArgs!.Dump);
    }

    [Fact]
    public void PollOnce_IoFailureWithNoFigurePresent_DoesNotRaiseFigureChanged()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { PollStatusThrows = new PortalIOException("Simulated failure.") };
        var service = new PortalConnectionService(protocol);
        var raised = 0;
        service.FigureChanged += (_, _) => raised++;

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsConnected);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void PollOnce_FigureAppears_RaisesFigureChangedOnce()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        var dump = new byte[1024];
        dump[0] = 0x42;
        protocol.EnqueueDump(dump);
        var service = new PortalConnectionService(protocol);
        var raisedCount = 0;
        byte[]? lastDump = null;
        service.FigureChanged += (_, e) => { raisedCount++; lastDump = e.Dump; };

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.True(service.IsConnected);
        Assert.True(service.IsFigurePresent);
        Assert.Equal(1, raisedCount);
        Assert.Equal(dump, lastDump);
    }

    [Fact]
    public void PollOnce_SameSlotAcrossTicks_DoesNotRaiseAgain()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01)); // same slot, second tick
        var service = new PortalConnectionService(protocol);
        var raisedCount = 0;
        service.FigureChanged += (_, _) => raisedCount++;

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public void PollOnce_FigureSwappedBetweenTwoTicks_RaisesWithTheNewDump()
    {
        // Arrange
        var newDump = new byte[1024];
        newDump[0] = 0x42;
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x03)); // just added, but not readable yet
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01)); // only the first block is readable
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(newDump);
        var service = new PortalConnectionService(protocol);
        var dumps = new List<byte[]?>();
        service.FigureChanged += (_, e) => dumps.Add(e.Dump);

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);
        protocol.Identity = [.. newDump.Take(16)];
        protocol.ReadFullDumpFailuresBeforeSuccess = 1;
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(2, dumps.Count);
        Assert.Equal(newDump, dumps[1]);
    }

    [Fact]
    public void PollOnce_SameFigurePutBackBetweenTwoTicks_DoesNotRaiseAgain()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { Identity = new byte[16] };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x03));
        var service = new PortalConnectionService(protocol);
        var raisedCount = 0;
        service.FigureChanged += (_, _) => raisedCount++;

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, raisedCount);
    }

    [Fact]
    public async Task PollOnce_FigureSwappedDuringAWrite_RaisesWithTheNewDump()
    {
        // Arrange: the write has already consumed the mark of the new figure.
        var newDump = new byte[1024];
        newDump[0] = 0x42;
        var protocol = new FakePortalProtocolClient { WriteDumpThrows = new PortalIOException("Simulated swap.") };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(newDump);
        var service = new PortalConnectionService(protocol);
        byte[]? lastDump = null;
        service.FigureChanged += (_, e) => lastDump = e.Dump;
        service.PollOnce(Token);

        // Act
        await service.WriteCurrentFigureAsync(new byte[1024], cancellationToken: Token);
        protocol.Identity = [.. newDump.Take(16)];
        service.PollOnce(Token);

        // Assert
        Assert.Equal(newDump, lastDump);
    }

    [Fact]
    public async Task PollOnce_PortalUnpluggedDuringAWrite_ClearsTheFigure()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { WriteDumpThrows = new PortalIOException("Simulated: unplugged."), ClosesOnWriteFailure = true };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        var service = new PortalConnectionService(protocol);
        var dumps = new List<byte[]?>();
        service.FigureChanged += (_, e) => dumps.Add(e.Dump);
        service.PollOnce(Token);

        // Act
        await service.WriteCurrentFigureAsync(new byte[1024], cancellationToken: Token);
        protocol.ConnectSucceeds = false;
        service.PollOnce(Token);

        // Assert
        Assert.Equal(2, dumps.Count);
        Assert.Null(dumps[1]);
        Assert.False(service.IsConnected);
    }

    [Fact]
    public async Task PollOnce_ConnectionDroppedForAMomentDuringAWrite_KeepsTheFigure()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient { WriteDumpThrows = new PortalIOException("Simulated glitch."), ClosesOnWriteFailure = true, Identity = new byte[16] };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        var service = new PortalConnectionService(protocol);
        var raised = 0;
        service.FigureChanged += (_, _) => raised++;
        service.PollOnce(Token);

        // Act
        await service.WriteCurrentFigureAsync(new byte[1024], cancellationToken: Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, raised);
        Assert.True(service.IsFigurePresent);
    }

    [Fact]
    public void PollOnce_FigureRemoved_RaisesWithNullDump()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x00)); // removed
        var service = new PortalConnectionService(protocol);
        PortalFigureChangedEventArgs? lastArgs = null;
        service.FigureChanged += (_, e) => lastArgs = e;

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsFigurePresent);
        Assert.NotNull(lastArgs);
        Assert.Null(lastArgs!.Dump);
    }

    [Fact]
    public void PollOnce_AsleepState_ResendsHandshakeWithoutFiguringChangedEvent()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Asleep, 0x00));
        var service = new PortalConnectionService(protocol);
        var raisedCount = 0;
        service.FigureChanged += (_, _) => raisedCount++;

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Contains(nameof(FakePortalProtocolClient.SendWakeHandshake), protocol.Calls);
        Assert.Equal(0, raisedCount);
    }

    [Fact]
    public void PollOnce_UnknownState_StaysConnectedAndSkipsTick()
    {
        // Arrange: a leftover command reply parses to Unknown, not a status - it must be skipped for
        // the tick, not treated as a device fault that tears the connection down.
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Unknown, 0x00));
        var service = new PortalConnectionService(protocol);
        var connectionStates = new List<bool>();
        service.ConnectionChanged += (_, connected) => connectionStates.Add(connected);

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.True(service.IsConnected);
        Assert.DoesNotContain(nameof(FakePortalProtocolClient.Disconnect), protocol.Calls);
        Assert.Equal([true], connectionStates);
    }

    [Fact]
    public void PollOnce_UnknownState_DoesNotBlockNextRealTransition()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Unknown, 0x00)); // leftover command reply
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x00)); // figure genuinely removed
        var service = new PortalConnectionService(protocol);
        PortalFigureChangedEventArgs? lastArgs = null;
        service.FigureChanged += (_, e) => lastArgs = e;

        // Act
        service.PollOnce(Token); // detect figure
        service.PollOnce(Token); // unknown - skipped
        service.PollOnce(Token); // genuine removal

        // Assert
        Assert.False(service.IsFigurePresent);
        Assert.NotNull(lastArgs);
        Assert.Null(lastArgs!.Dump);
    }

    [Fact]
    public void PollOnce_ReadFailsThenSucceeds_DoesNotLatchSlot_AndRetries()
    {
        // Arrange: _lastSlot must not be committed on a failed read right after placement, or every
        // later same-slot poll short-circuits and the figure never loads.
        var protocol = new FakePortalProtocolClient { ReadFullDumpFailuresBeforeSuccess = 1 };
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01)); // present - read throws
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01)); // still present - retry
        protocol.EnqueueDump(new byte[1024]);
        var service = new PortalConnectionService(protocol);
        var raised = 0;
        byte[]? lastDump = null;
        service.FigureChanged += (_, e) => { raised++; lastDump = e.Dump; };

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Equal(0, raised);
        Assert.False(service.IsFigurePresent);

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, raised);
        Assert.True(service.IsFigurePresent);
        Assert.NotNull(lastDump);
    }

    [Fact]
    public async Task WriteCurrentFigureAsync_NoFigurePresent_FailsWithoutCallingProtocol()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        var service = new PortalConnectionService(protocol);

        // Act
        var result = await service.WriteCurrentFigureAsync(new byte[1024], cancellationToken: Token);

        // Assert
        Assert.False(result.Success);
        Assert.DoesNotContain(nameof(FakePortalProtocolClient.WriteDump), protocol.Calls);
    }

    [Fact]
    public async Task WriteCurrentFigureAsync_FigurePresent_DelegatesToProtocol()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        var service = new PortalConnectionService(protocol);
        service.PollOnce(Token);

        // Act
        var result = await service.WriteCurrentFigureAsync(new byte[1024], cancellationToken: Token);

        // Assert
        Assert.True(result.Success);
        Assert.Contains(nameof(FakePortalProtocolClient.WriteDump), protocol.Calls);
    }

    [Fact]
    public void PollOnce_SameFigureAsBefore_RaisesFigureChangedOnlyOnce()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        protocol.EnqueueDump(new byte[1024]);
        protocol.EnqueueStatus(new PortalStatus(PortalState.Normal, 0x01));
        var service = new PortalConnectionService(protocol);
        var raised = 0;
        service.FigureChanged += (_, _) => raised++;

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, raised);
    }

    [Fact]
    public void PollOnce_AlreadyStopped_DoesNotOpenThePortalAgain()
    {
        // Arrange
        var protocol = new FakePortalProtocolClient();
        var service = new PortalConnectionService(protocol);

        // Act
        service.PollOnce(new CancellationToken(canceled: true));

        // Assert
        Assert.Empty(protocol.Calls);
    }
}
