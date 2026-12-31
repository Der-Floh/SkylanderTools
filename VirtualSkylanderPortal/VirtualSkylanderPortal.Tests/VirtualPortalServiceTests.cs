using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class VirtualPortalServiceTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly VirtualPortalService _service;

    public VirtualPortalServiceTests() => _service = _portal.CreateService();

    [Fact]
    public async Task Add_TakesTheFirstFreePlace()
    {
        _portal.Load(0, 100, 0);

        var state = await _service.AddAsync(TestCatalog.SonicBoom);

        Assert.Equal("0:100/0 1:1/0", _portal.Content);
        Assert.Equal([new LoadedFigure(0, 100, 0), new LoadedFigure(1, 1, 0)], state.Figures.SelectMany(figure => figure.Chips).Select(chip => chip.Loaded));
        Assert.Equal("Fake", state.PortalName);
    }

    [Fact]
    public async Task State_TellsWhichFiguresAreFromTheApp()
    {
        _portal.Load(0, 4, 0);
        await _service.PlaceAsync(1, TestCatalog.HootLoopTop);
        _portal.Load(5, 1008, 0x2000);
        await _service.AddAsync(TestCatalog.SonicBoom);
        var state = await _service.AddAsync(TestCatalog.FreeRangerTop, TestCatalog.FreeRangerBottom);

        Assert.Equal([(0, false), (1, false), (2, true), (3, true)], state.Figures.Select(figure => (figure.Place, figure.IsFromApp)));
    }

    [Fact]
    public async Task Add_IgnoresAFigureThatIsAlreadyOnThePortal()
    {
        await _service.PlaceAsync(2, TestCatalog.SonicBoom);

        await _service.AddAsync(TestCatalog.SonicBoom);

        Assert.Equal("2:1/0", _portal.Content);
    }

    [Fact]
    public async Task Add_FailsOnAFullPortal()
    {
        foreach (var entry in new[] { TestCatalog.Whirlwind, TestCatalog.SonicBoom, TestCatalog.Warnado, TestCatalog.LightningRod })
            await _service.AddAsync(entry);

        await Assert.ThrowsAsync<VirtualPortalException>(() => _service.AddAsync(TestCatalog.Bash));

        Assert.Equal("0:0/0 1:1/0 2:2/0 3:3/0", _portal.Content);
    }

    [Fact]
    public async Task Place_ReplacesTheFigureOnThePlace()
    {
        await _service.PlaceAsync(1, TestCatalog.SonicBoom);

        await _service.PlaceAsync(1, TestCatalog.Warnado);

        Assert.Equal("1:2/0", _portal.Content);
    }

    [Fact]
    public async Task Place_MovesAFigureFromAnotherPlace()
    {
        await _service.PlaceAsync(0, TestCatalog.SonicBoom);
        await _service.PlaceAsync(3, TestCatalog.Warnado);

        await _service.PlaceAsync(3, TestCatalog.SonicBoom);

        Assert.Equal("3:1/0", _portal.Content);
    }

    [Fact]
    public async Task Place_KeepsAFigureThatWasLoadedFromAnotherFile()
    {
        _portal.Load(0, 1, 0);

        var exception = await Assert.ThrowsAsync<VirtualPortalException>(() => _service.PlaceAsync(2, TestCatalog.SonicBoom));

        Assert.Contains("Sonic Boom was loaded from another file", exception.Message);
        Assert.Equal("0:1/0", _portal.Content);
    }

    [Fact]
    public async Task Place_WithTwoOfAKind_KeepsBoth()
    {
        await _service.PlaceAsync(0, TestCatalog.SonicBoom);
        _portal.Load(1, 1, 0);

        await Assert.ThrowsAsync<VirtualPortalException>(() => _service.PlaceAsync(2, TestCatalog.SonicBoom));

        Assert.Equal("0:1/0 1:1/0", _portal.Content);
    }

    [Fact]
    public async Task Toggle_AddsAndRemoves()
    {
        await _service.ToggleAsync(TestCatalog.SonicBoom);
        Assert.Equal("0:1/0", _portal.Content);

        await _service.ToggleAsync(TestCatalog.SonicBoom);
        Assert.Empty(_portal.Content);
    }

    [Fact]
    public async Task Toggle_ReplacesAnotherFigureOfTheSameKind()
    {
        var first = FakeFigureStore.GetChip(TestCatalog.SonicBoom);
        var second = Assert.Single(_portal.Store.Add(TestCatalog.SonicBoom));
        await _service.AddAsync(TestCatalog.Bash);
        await _service.ToggleAsync(first);
        Assert.Equal(first.File, _portal.OpenFiles[1]);

        var state = await _service.ToggleAsync(second);
        Assert.Equal("0:4/0 1:1/0", _portal.Content);
        Assert.Equal(second.File, _portal.OpenFiles[1]);
        Assert.Equal((second, true), (state.Figures[1].Chips[0].Chip, state.Figures[1].IsFromApp));

        await _service.AddAsync(first);
        Assert.Equal(second.File, _portal.OpenFiles[1]);

        await _service.ToggleAsync(second);
        Assert.Equal("0:4/0", _portal.Content);
    }

    [Fact]
    public async Task Place_MovesToWhereAnotherFigureOfTheSameKindWasReplaced()
    {
        var second = Assert.Single(_portal.Store.Add(TestCatalog.SonicBoom));
        await _service.PlaceAsync(0, TestCatalog.SonicBoom);

        await _service.PlaceAsync(3, second);

        Assert.Equal("3:1/0", _portal.Content);
        Assert.Equal(second.File, _portal.OpenFiles[3]);
    }

    [Fact]
    public async Task Remove_IgnoresAnEmptyPlace()
    {
        await _service.AddAsync(TestCatalog.SonicBoom);

        await _service.RemoveAsync(1);

        Assert.Equal("0:1/0", _portal.Content);
    }

    [Fact]
    public async Task RemoveGames_KeepsFiguresOfOtherGamesAndFromOtherFiles()
    {
        var giant = TestCatalog.Figures.GetFigures(SkylanderGame.Giants)[0].Variants[0].Entry!;
        await _service.AddAsync(TestCatalog.SonicBoom);
        await _service.AddAsync(giant);
        await _service.AddAsync(TestCatalog.Warnado);
        _portal.Load(3, 4, 0);
        _portal.Load(FakeVirtualPortal.SlotCount - 1, 5, 0);

        var state = await _service.RemoveGamesAsync([SkylanderGame.SpyrosAdventure]);

        Assert.Equal($"1:{giant.Id}/{giant.VariantNumber} 3:4/0 7:5/0", _portal.Content);
        Assert.Equal([1, 3], state.Figures.Select(figure => figure.Place));

        await _service.RemoveGamesAsync([SkylanderGame.SpyrosAdventure, SkylanderGame.Giants, SkylanderGame.SwapForce]);

        Assert.Equal("3:4/0 7:5/0", _portal.Content);
    }

    [Fact]
    public async Task Requests_RunInTheOrderTheyWereMade()
    {
        _portal.Delay = TimeSpan.FromMilliseconds(5);

        await Task.WhenAll(
            _service.AddAsync(TestCatalog.Whirlwind),
            _service.PlaceAsync(0, TestCatalog.SonicBoom),
            _service.RemoveGamesAsync([SkylanderGame.SpyrosAdventure]),
            _service.AddAsync(TestCatalog.Warnado),
            _service.PlaceAsync(2, TestCatalog.Warnado));

        Assert.Equal("2:2/0", _portal.Content);
    }

    [Fact]
    public async Task AFailedRequest_DoesNotStopTheNextOne()
    {
        _portal.NextFailure = "cannot open file";

        var failed = _service.AddAsync(TestCatalog.Whirlwind);
        var next = _service.AddAsync(TestCatalog.SonicBoom);

        await Assert.ThrowsAsync<VirtualPortalException>(() => failed);
        await next;
        Assert.Equal("0:1/0", _portal.Content);
    }

    [Fact]
    public async Task WithoutAPortal_EveryRequestFails()
    {
        _portal.IsOnline = false;

        await Assert.ThrowsAsync<VirtualPortalException>(_service.GetStateAsync);
        await Assert.ThrowsAsync<VirtualPortalException>(() => _service.AddAsync(TestCatalog.Bash));
    }
}
