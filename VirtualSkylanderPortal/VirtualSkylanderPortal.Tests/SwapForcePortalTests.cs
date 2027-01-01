using System.Diagnostics;

using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

using static VirtualSkylanderPortal.Tests.TestCatalog;

namespace VirtualSkylanderPortal.Tests;

/// <summary>SWAP Force figures on the portal, whose halves are figures of their own for the emulator.</summary>
public class SwapForcePortalTests
{
    private const string HootLoop = "2008+1008";
    private const string FreeRanger = "2001+1001";
    private const string HootRanger = "2008+1001";
    private const string FreeLoop = "2001+1008";

    private static readonly TimeSpan TimerResolution = TimeSpan.FromMilliseconds(16);

    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeFigureStore _store;
    private readonly VirtualPortalService _service;

    public SwapForcePortalTests()
    {
        _store = _portal.Store;
        _service = new VirtualPortalService(new VirtualPortalSelector([_portal]), _store, Repository) { PairingTime = TimeSpan.FromMilliseconds(50) };
    }

    [Fact]
    public async Task Toggle_PutsBothHalvesOnOnePlaceAndTakesThemOff()
    {
        await _service.AddAsync(Bash);

        var state = await _service.ToggleAsync(HootLoopTop, HootLoopBottom);
        Assert.Equal("0:4/0 1:2008/8192 5:1008/8192", _portal.Content);
        Assert.Equal([(0, 1), (1, 2)], state.Figures.Select(figure => (figure.Place, figure.Chips.Count)));

        await _service.ToggleAsync(HootLoopTop, HootLoopBottom);
        Assert.Equal("0:4/0", _portal.Content);
    }

    [Fact]
    public async Task EveryPlace_HasRoomForBothHalves()
    {
        for (ushort character = 0; character < _service.PlaceCount; character++)
            await _service.AddAsync(Repository.FindEntry((ushort)(2000 + character), 0x2000)!, Repository.FindEntry((ushort)(1000 + character), 0x2000)!);

        Assert.Equal(FakeVirtualPortal.SlotCount, (await _portal.GetFiguresAsync(TestContext.Current.CancellationToken)).Count);
        Assert.Equal("2000+1000 2001+1001 2002+1002 2003+1003", _portal.Game.Figures);
        await Assert.ThrowsAsync<VirtualPortalException>(() => _service.AddAsync(HootLoopTop, HootLoopBottom));
    }

    [Fact]
    public async Task Swap_ForAHalfThatIsFree_ChangesOnlyThatHalf()
    {
        await AddHootLoopAsync();

        var state = await _service.SwapAsync(0, FreeRangerBottom);
        Assert.Equal(HootRanger, _portal.Game.Figures);
        Assert.Equal([new LoadedFigure(0, 2008, 0x2000), new LoadedFigure(4, 1001, 0x2000)], Assert.Single(state.Figures).Chips.Select(chip => chip.Loaded));

        await _service.SwapAsync(0, FreeRangerTop);
        Assert.Equal(FreeRanger, _portal.Game.Figures);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Swap_ForAHalfInUse_GivesTheOtherFigureTheOldOne(bool isTopSwapped)
    {
        await AddHootLoopAsync();
        await _service.AddAsync(FreeRangerTop, FreeRangerBottom);

        await _service.SwapAsync(0, isTopSwapped ? FreeRangerTop : FreeRangerBottom);

        Assert.Equal($"{FreeLoop} {HootRanger}", _portal.Game.Figures);
        Assert.Equal(isTopSwapped ? "0:2001/8192 1:2008/8192 4:1008/8192 5:1001/8192" : "0:2008/8192 1:2001/8192 4:1001/8192 5:1008/8192", _portal.Content);
    }

    [Fact]
    public async Task TheHalvesOfTwoFigures_NeverComeTogether()
    {
        await AddHootLoopAsync();
        var time = Stopwatch.StartNew();

        await _service.AddAsync(FreeRangerTop, FreeRangerBottom);

        Assert.InRange(time.Elapsed, _service.PairingTime - TimerResolution, TimeSpan.MaxValue);
    }

    [Fact]
    public async Task Swap_ForTheCurrentHalf_ChangesNothing()
    {
        await AddHootLoopAsync();
        _portal.NextFailure = "nothing should be changed";

        await _service.SwapAsync(0, HootLoopTop);

        Assert.Equal(HootLoop, _portal.Game.Figures);
    }

    [Fact]
    public async Task Swap_AddsAHalfThatIsMissing()
    {
        await _service.PlaceAsync(2, HootLoopTop);

        await _service.SwapAsync(2, HootLoopBottom);

        Assert.Equal(HootLoop, _portal.Game.Figures);
        Assert.Equal("2:2008/8192 6:1008/8192", _portal.Content);
    }

    [Fact]
    public async Task Swap_ThatWouldLeaveASingleHalf_TakesItOff()
    {
        await _service.AddAsync(FreeRangerTop, FreeRangerBottom);
        await _service.PlaceAsync(2, HootLoopTop);

        await _service.SwapAsync(2, FreeRangerBottom);

        Assert.Equal(HootRanger, _portal.Game.Figures);
        Assert.Equal("2:2008/8192 6:1001/8192", _portal.Content);
    }

    [Fact]
    public async Task Swap_KeepsHalvesFromOtherFiles()
    {
        _portal.Load(0, 2008, 0x2000);
        _portal.Load(4, 1008, 0x2000);

        var exception = await Assert.ThrowsAsync<VirtualPortalException>(() => _service.SwapAsync(0, FreeRangerBottom));

        Assert.Equal("Hoot Loop (Top) was loaded from another file, so it can only be moved in Fake.", exception.Message);
        Assert.Equal(HootLoop, _portal.Game.Figures);
    }

    [Fact]
    public async Task Swap_ForAnotherFigureOfTheSameHalf_ReplacesOnlyThatHalf()
    {
        await AddHootLoopAsync();
        var top = Assert.Single(_store.Add(HootLoopTop));

        await _service.SwapAsync(0, top);

        Assert.Equal(HootLoop, _portal.Game.Figures);
        Assert.Equal((top.File, FakeFigureStore.GetChip(HootLoopBottom).File), (_portal.OpenFiles[0], _portal.OpenFiles[4]));
    }

    [Fact]
    public async Task Swap_WithoutAFigure_Fails()
        => await Assert.ThrowsAsync<VirtualPortalException>(() => _service.SwapAsync(0, FreeRangerBottom));

    [Fact]
    public async Task Swap_WithoutAFile_KeepsTheFigure()
    {
        await AddHootLoopAsync();
        _store.Broken = FreeRangerBottom;

        await Assert.ThrowsAsync<IOException>(() => _service.SwapAsync(0, FreeRangerBottom));
        await Assert.ThrowsAsync<IOException>(() => _service.PlaceAsync(0, FreeRangerTop, FreeRangerBottom));

        Assert.Equal(HootLoop, _portal.Game.Figures);
    }

    [Fact]
    public async Task Place_TakesFiguresOffThatUseAHalf()
    {
        await AddHootLoopAsync();
        await _service.SwapAsync(0, FreeRangerBottom);
        await _service.AddAsync(Bash);

        await _service.PlaceAsync(3, HootLoopTop, HootLoopBottom);

        Assert.Equal("1:4/0 3:2008/8192 7:1008/8192", _portal.Content);
    }

    [Fact]
    public async Task Place_MovesASwappedFigure()
    {
        await AddHootLoopAsync();
        await _service.SwapAsync(0, FreeRangerBottom);

        await _service.PlaceAsync(1, HootLoopTop, FreeRangerBottom);

        Assert.Equal("1:2008/8192 5:1001/8192", _portal.Content);
        Assert.Equal(HootRanger, _portal.Game.Figures);
    }

    [Fact]
    public async Task Toggle_TakesTheFigureWithTheTopOff_AndThenTheOneWithTheBottom()
    {
        await AddHootLoopAsync();
        await _service.AddAsync(FreeRangerTop, FreeRangerBottom);
        await _service.SwapAsync(0, FreeRangerBottom);

        await _service.ToggleAsync(HootLoopTop, HootLoopBottom);
        Assert.Equal(FreeLoop, _portal.Game.Figures);

        await _service.ToggleAsync(HootLoopTop, HootLoopBottom);
        Assert.Empty(_portal.Content);

        await _service.ToggleAsync(HootLoopTop, HootLoopBottom);
        Assert.Equal(HootLoop, _portal.Game.Figures);
    }

    [Fact]
    public async Task RemoveGames_RemovesBothHalves()
    {
        await AddHootLoopAsync();
        await _service.AddAsync(Bash);

        await _service.RemoveGamesAsync([SkylanderGame.SwapForce]);

        Assert.Equal("1:4/0", _portal.Content);
    }

    [Fact]
    public async Task FiguresThatAreNotHalves_BlockTheSlotsForBottoms()
    {
        _portal.Load(4, 5, 0);

        var state = await AddHootLoopAsync();

        Assert.Equal("1:2008/8192 4:5/0 5:1008/8192", _portal.Content);
        Assert.Equal([1], state.Figures.Select(figure => figure.Place));
    }

    [Fact]
    public async Task ABottomBehindAnotherFigure_IsNotAPartOfIt()
    {
        _portal.Load(0, 5, 0);
        _portal.Load(4, 1008, 0x2000);
        _portal.Load(6, 1001, 0x2000);

        var state = await _service.GetStateAsync();

        Assert.Equal([(0, 5), (2, 1001)], state.Figures.Select(figure => (figure.Place, (int)Assert.Single(figure.Chips).Loaded.CharacterId)));
    }

    private Task<PortalState> AddHootLoopAsync() => _service.AddAsync(HootLoopTop, HootLoopBottom);
}
