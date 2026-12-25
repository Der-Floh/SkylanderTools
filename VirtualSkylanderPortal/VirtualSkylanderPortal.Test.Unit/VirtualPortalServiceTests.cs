using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class VirtualPortalServiceTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly VirtualPortalService _service;

    public VirtualPortalServiceTests()
        => _service = new VirtualPortalService(new VirtualPortalSelector([_portal]), new FakeFigureStore(_portal), TestCatalog.Repository);

    [Fact]
    public async Task Add_TakesTheFirstFreeSlot()
    {
        _portal.Load(0, 100, 0);

        var state = await _service.AddAsync(TestCatalog.SonicBoom);

        Assert.Equal("0:100/0 1:1/0", _portal.Content);
        Assert.Equal([new LoadedFigure(0, 100, 0), new LoadedFigure(1, 1, 0)], state.Figures);
        Assert.Equal("Fake", state.PortalName);
    }

    [Fact]
    public async Task Add_IgnoresAFigureThatIsAlreadyOnThePortal()
    {
        await _service.PlaceAsync(TestCatalog.SonicBoom, 2);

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
    public async Task Place_ReplacesTheFigureOnTheSlot()
    {
        await _service.PlaceAsync(TestCatalog.SonicBoom, 1);

        await _service.PlaceAsync(TestCatalog.Warnado, 1);

        Assert.Equal("1:2/0", _portal.Content);
    }

    [Fact]
    public async Task Place_MovesAFigureFromAnotherSlot()
    {
        await _service.PlaceAsync(TestCatalog.SonicBoom, 0);
        await _service.PlaceAsync(TestCatalog.Warnado, 3);

        await _service.PlaceAsync(TestCatalog.SonicBoom, 3);

        Assert.Equal("3:1/0", _portal.Content);
    }

    [Fact]
    public async Task Place_KeepsAFigureThatWasLoadedFromAnotherFile()
    {
        _portal.Load(0, 1, 0);

        var exception = await Assert.ThrowsAsync<VirtualPortalException>(() => _service.PlaceAsync(TestCatalog.SonicBoom, 2));

        Assert.Contains("Sonic Boom was loaded from another file", exception.Message);
        Assert.Equal("0:1/0", _portal.Content);
    }

    [Fact]
    public async Task Place_WithTwoOfAKind_KeepsBoth()
    {
        await _service.PlaceAsync(TestCatalog.SonicBoom, 0);
        _portal.Load(1, 1, 0);

        await Assert.ThrowsAsync<VirtualPortalException>(() => _service.PlaceAsync(TestCatalog.SonicBoom, 2));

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
    public async Task Remove_IgnoresAnEmptySlot()
    {
        await _service.AddAsync(TestCatalog.SonicBoom);

        await _service.RemoveAsync(1);

        Assert.Equal("0:1/0", _portal.Content);
    }

    [Fact]
    public async Task RemoveGame_KeepsFiguresOfOtherGamesAndFromOtherFiles()
    {
        var giant = TestCatalog.Figures.GetFigures(SkylanderGame.Giants)[0].Variants[0].Entry!;
        await _service.AddAsync(TestCatalog.SonicBoom);
        await _service.AddAsync(giant);
        await _service.AddAsync(TestCatalog.Warnado);
        _portal.Load(3, 4, 0);
        _portal.Load(FakeVirtualPortal.SlotCount - 1, 5, 0);

        var state = await _service.RemoveGameAsync(SkylanderGame.SpyrosAdventure);

        Assert.Equal($"1:{giant.Id}/{giant.VariantNumber} 3:4/0 7:5/0", _portal.Content);
        Assert.Equal([1, 3], state.Figures.Select(figure => figure.Slot));
    }

    [Fact]
    public async Task Requests_RunInTheOrderTheyWereMade()
    {
        _portal.Delay = TimeSpan.FromMilliseconds(5);

        await Task.WhenAll(
            _service.AddAsync(TestCatalog.Whirlwind),
            _service.PlaceAsync(TestCatalog.SonicBoom, 0),
            _service.RemoveGameAsync(SkylanderGame.SpyrosAdventure),
            _service.AddAsync(TestCatalog.Warnado),
            _service.PlaceAsync(TestCatalog.Warnado, 2));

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
