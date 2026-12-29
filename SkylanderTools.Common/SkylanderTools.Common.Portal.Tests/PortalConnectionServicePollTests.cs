using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalConnectionServicePollTests
{
    private readonly FakePortalProtocolClient _protocol = new();
    private readonly List<PortalFiguresChangedEventArgs> _reports = [];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IReadOnlyList<PortalFigure> Figures => _reports[^1].Figures;

    [Fact]
    public void PollOnce_ConnectFails_StaysDisconnected()
    {
        // Arrange
        _protocol.ConnectSucceeds = false;
        var service = CreateService();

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
        _protocol.ConnectSucceeds = false;
        var service = CreateService();
        var connectionStates = new List<bool>();
        service.ConnectionChanged += (_, connected) => connectionStates.Add(connected);

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Equal([false], connectionStates);
    }

    [Fact]
    public void PollOnce_IoFailureWhileFiguresArePresent_ClearsThemAndDisconnects()
    {
        // Arrange: a genuine I/O failure must clear stale figures via the same event as a normal
        // removal, not just disconnect silently.
        var service = CreateServiceWith(slots: [0]);

        // Act
        _protocol.PollStatusThrows = new PortalIOException("Simulated: device unplugged.");
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsConnected);
        Assert.Empty(Figures);
    }

    [Fact]
    public void PollOnce_IoFailureWithoutFigures_ReportsNone()
    {
        // Arrange
        _protocol.PollStatusThrows = new PortalIOException("Simulated failure.");
        var service = CreateService();

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.False(service.IsConnected);
        Assert.Empty(_reports);
    }

    // A portal gives every new figure the next slot, so the fifth one is on slot 4.
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(15)]
    public void PollOnce_FigureAppears_ReportsWhichOneItIsAndThenItsContent(int slot)
    {
        // Arrange & Act
        var service = CreateServiceWith(slots: [slot]);
        _protocol.EnqueuePresence(GetBits(slot));
        service.PollOnce(Token);

        // Assert
        Assert.True(service.IsConnected);
        Assert.Equal(2, _reports.Count);
        Assert.Empty(_reports[0].Figures);
        var unread = Assert.Single(_reports[0].Unread);
        Assert.Equal(slot, unread.Slot);
        Assert.Equal(_protocol.Figures[slot].Take(32), unread.Header);
        Assert.Empty(_reports[1].Unread);
        var figure = Assert.Single(_reports[1].Figures);
        Assert.Equal(slot, figure.Slot);
        Assert.Equal(_protocol.Figures[slot], figure.Dump);
    }

    [Fact]
    public void PollOnce_SeveralFiguresAtOnce_ReportsAllOfThemAndThenTheirContentsOneAfterAnother()
    {
        // Arrange & Act
        CreateServiceWith(slots: [0, 1, 4]);

        // Assert
        Assert.Equal([[], [0], [0, 1], [0, 1, 4]], _reports.Select(report => report.Figures.Select(figure => figure.Slot)));
        Assert.Equal([[0, 1, 4], [1, 4], [4], []], _reports.Select(report => report.Unread.Select(figure => figure.Slot)));
        Assert.All(_reports.SelectMany(report => report.Unread), figure => Assert.NotNull(figure.Header));
    }

    [Fact]
    public void PollOnce_TellsWhetherFiguresAreLeftToRead()
    {
        // Arrange
        var service = CreateService();
        _protocol.Figures[0] = CreateDump(0);
        _protocol.Figures[1] = CreateDump(1);

        // Act
        var results = Enumerable.Range(0, 3).Select(_ =>
        {
            _protocol.EnqueuePresence(GetBits(0, 1));
            return service.PollOnce(Token);
        });

        // Assert
        Assert.Equal([true, false, false], results.ToList());
    }

    [Fact]
    public void PollOnce_ReportsTheFiguresInTheOrderTheyWerePlaced()
    {
        // Arrange
        var service = CreateServiceWith(slots: [6]);

        // Act: a figure that was on the portal before gets its slot back.
        _protocol.Figures[2] = CreateDump(2);
        _protocol.EnqueuePresence(GetBits(2, 6));
        service.PollOnce(Token);

        // Assert
        Assert.Equal([6, 2], Figures.Select(figure => figure.Slot));
    }

    [Fact]
    public void PollOnce_FigureThatStays_KeepsItsInstance()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0, 1]);
        var stays = Figures[1];

        // Act
        _protocol.EnqueuePresence(GetBits(1));
        service.PollOnce(Token);

        // Assert
        Assert.Same(stays, Assert.Single(Figures));
    }

    [Fact]
    public void PollOnce_FigureThatCannotBeRead_DoesNotHoldUpTheOthers()
    {
        // Arrange
        var service = CreateService();
        _protocol.Figures[1] = CreateDump(1);
        _protocol.EnqueuePresence(GetBits(0, 1));

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, Assert.Single(Figures).Slot);
        Assert.Equal(new UnreadPortalFigure(0, null), Assert.Single(_reports[^1].Unread));

        // Act
        _protocol.EnqueuePresence(GetBits(1));
        service.PollOnce(Token);

        // Assert
        Assert.Equal(1, Assert.Single(Figures).Slot);
        Assert.Empty(_reports[^1].Unread);
    }

    [Fact]
    public void PollOnce_FigureSwappedWhileItIsRead_ReadsTheNewOneNext()
    {
        // Arrange
        var service = CreateService();
        var newDump = CreateDump(0x42);
        _protocol.Figures[0] = CreateDump(0);
        _protocol.OnReadDump = () => _protocol.Figures[0] = newDump;
        _protocol.EnqueuePresence(GetBits(0));
        _protocol.EnqueuePresence(GetBits(0));

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(newDump, Assert.Single(Figures).Dump);
        Assert.Equal([0, 0x42], _reports.SelectMany(report => report.Unread).Select(figure => figure.Header![0]));
    }

    [Fact]
    public void PollOnce_FigureSwappedBetweenTwoTicks_ReportsTheNewOne()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0, 1]);
        var other = Figures[1];
        var newDump = CreateDump(0x42);

        // Act: the new figure is just added but not readable yet, and can be read one tick later.
        _protocol.Figures.Remove(0);
        _protocol.EnqueuePresence(GetBits(1) | 0b11);
        service.PollOnce(Token);
        var reportsBefore = _reports.Count;
        _protocol.Figures[0] = newDump;
        _protocol.EnqueuePresence(GetBits(0, 1));
        service.PollOnce(Token);

        // Assert
        Assert.Equal(reportsBefore + 2, _reports.Count);
        Assert.Same(other, Figures[0]);
        Assert.Equal(newDump, Figures[1].Dump);
    }

    [Fact]
    public void PollOnce_SameFigurePutBackBetweenTwoTicks_DoesNotReportAgain()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0]);
        var reportsBefore = _reports.Count;

        // Act
        _protocol.EnqueuePresence(0b11);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(reportsBefore, _reports.Count);
    }

    [Fact]
    public async Task PollOnce_FigureSwappedDuringAWrite_ReportsTheNewOne()
    {
        // Arrange: the write has already consumed the mark of the new figure.
        var service = CreateServiceWith(slots: [0, 1]);
        var newDump = CreateDump(0x42);
        _protocol.WriteDumpThrows = new PortalIOException("Simulated swap.");

        // Act
        await service.WriteFigureAsync(Figures[0], new byte[1024], cancellationToken: Token);
        _protocol.Figures[1] = newDump;
        _protocol.EnqueuePresence(GetBits(0, 1));
        service.PollOnce(Token);

        // Assert
        Assert.Equal(newDump, Figures[1].Dump);
    }

    [Fact]
    public async Task PollOnce_PortalUnpluggedDuringAWrite_ClearsTheFigures()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0, 1]);
        _protocol.WriteDumpThrows = new PortalIOException("Simulated: unplugged.");
        _protocol.ClosesOnWriteFailure = true;

        // Act
        await service.WriteFigureAsync(Figures[0], new byte[1024], cancellationToken: Token);
        _protocol.ConnectSucceeds = false;
        service.PollOnce(Token);

        // Assert
        Assert.Empty(Figures);
        Assert.False(service.IsConnected);
    }

    [Fact]
    public async Task PollOnce_ConnectionDroppedForAMomentDuringAWrite_KeepsTheFigures()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0]);
        var reportsBefore = _reports.Count;
        _protocol.WriteDumpThrows = new PortalIOException("Simulated glitch.");
        _protocol.ClosesOnWriteFailure = true;

        // Act
        await service.WriteFigureAsync(Figures[0], new byte[1024], cancellationToken: Token);
        _protocol.EnqueuePresence(GetBits(0));
        service.PollOnce(Token);

        // Assert
        Assert.Equal(reportsBefore, _reports.Count);
    }

    [Fact]
    public void PollOnce_BothHalvesTakenOff_ReportsItOnce()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0, 1]);
        var reportsBefore = _reports.Count;

        // Act
        _protocol.EnqueuePresence(0);
        service.PollOnce(Token);

        // Assert
        Assert.Equal(reportsBefore + 1, _reports.Count);
        Assert.Empty(Figures);
    }

    [Fact]
    public void PollOnce_AsleepState_ResendsHandshakeWithoutReportingFigures()
    {
        // Arrange
        _protocol.EnqueueStatus(new PortalStatus(PortalState.Asleep, default));
        var service = CreateService();

        // Act
        var hasFiguresLeftToRead = service.PollOnce(Token);

        // Assert
        Assert.False(hasFiguresLeftToRead);
        Assert.Contains(nameof(FakePortalProtocolClient.SendWakeHandshake), _protocol.Calls);
        Assert.Empty(_reports);
    }

    [Fact]
    public void PollOnce_UnknownState_StaysConnectedAndSkipsTick()
    {
        // Arrange: a leftover command reply parses to Unknown, not a status - it must be skipped for
        // the tick, not treated as a device fault that tears the connection down.
        var service = CreateServiceWith(slots: [0]);
        var reportsBefore = _reports.Count;
        var connectionStates = new List<bool>();
        service.ConnectionChanged += (_, connected) => connectionStates.Add(connected);

        // Act
        _protocol.EnqueueStatus(new PortalStatus(PortalState.Unknown, default));
        service.PollOnce(Token);

        // Assert
        Assert.True(service.IsConnected);
        Assert.DoesNotContain(nameof(FakePortalProtocolClient.Disconnect), _protocol.Calls);
        Assert.Empty(connectionStates);
        Assert.Equal(reportsBefore, _reports.Count);
    }

    [Fact]
    public void PollOnce_UnknownState_DoesNotBlockNextRealTransition()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0]);
        _protocol.EnqueueStatus(new PortalStatus(PortalState.Unknown, default)); // leftover command reply
        _protocol.EnqueuePresence(0); // figure genuinely removed

        // Act
        service.PollOnce(Token);
        service.PollOnce(Token);

        // Assert
        Assert.Empty(Figures);
    }

    [Fact]
    public void PollOnce_ReadFailsThenSucceeds_Retries()
    {
        // Arrange: a figure must not count as known after a failed read right after placement, or it
        // would never load.
        var service = CreateService();
        _protocol.EnqueuePresence(GetBits(0));
        _protocol.EnqueuePresence(GetBits(0));

        // Act
        service.PollOnce(Token);

        // Assert
        Assert.Empty(Figures);
        Assert.Null(Assert.Single(_reports[^1].Unread).Header);

        // Act
        _protocol.Figures[0] = CreateDump(0);
        service.PollOnce(Token);

        // Assert
        Assert.Single(Figures);
        Assert.Empty(_reports[^1].Unread);
    }

    [Fact]
    public async Task WriteFigureAsync_WritesToTheSlotOfTheFigure()
    {
        // Arrange
        var service = CreateServiceWith(slots: [0, 5]);

        // Act
        var result = await service.WriteFigureAsync(Figures[1], new byte[1024], cancellationToken: Token);

        // Assert
        Assert.True(result.Success);
        Assert.Equal([5], _protocol.WrittenSlots);
    }

    [Fact]
    public async Task WriteFigureAsync_FigureIsGone_FailsWithoutWriting()
    {
        // Arrange: another figure has taken its slot.
        var service = CreateServiceWith(slots: [0]);
        var gone = Figures[0];
        _protocol.Figures[0] = CreateDump(0x42);
        _protocol.EnqueuePresence(0b11);
        service.PollOnce(Token);

        // Act
        var result = await service.WriteFigureAsync(gone, new byte[1024], cancellationToken: Token);

        // Assert
        Assert.False(result.Success);
        Assert.Empty(_protocol.WrittenSlots);
    }

    [Fact]
    public void PollOnce_AlreadyStopped_DoesNotOpenThePortalAgain()
    {
        // Arrange
        var service = CreateService();

        // Act
        service.PollOnce(new CancellationToken(canceled: true));

        // Assert
        Assert.Empty(_protocol.Calls);
    }

    private PortalConnectionService CreateService()
    {
        var service = new PortalConnectionService(_protocol);
        service.FiguresChanged += (_, e) => _reports.Add(e);
        return service;
    }

    private PortalConnectionService CreateServiceWith(int[] slots)
    {
        var service = CreateService();
        foreach (var slot in slots)
            _protocol.Figures[slot] = CreateDump((byte)slot);
        foreach (var _ in slots)
        {
            _protocol.EnqueuePresence(GetBits(slots));
            service.PollOnce(Token);
        }
        return service;
    }

    private static uint GetBits(params int[] slots) => slots.Aggregate(0u, (bits, slot) => bits | 1u << (slot * 2));

    private static byte[] CreateDump(byte firstByte)
    {
        var dump = new byte[1024];
        dump[0] = firstByte;
        return dump;
    }
}
