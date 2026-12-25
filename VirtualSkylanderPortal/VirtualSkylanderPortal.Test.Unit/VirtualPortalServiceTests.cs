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
        => _service = new VirtualPortalService(new VirtualPortalSelector([_portal]), new FakeFigureStore());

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
    public async Task Clear_LeavesTheSlotsAloneThatTheAppDoesNotShow()
    {
        _portal.Load(FakeVirtualPortal.SlotCount - 1, 100, 0);
        await _service.AddAsync(TestCatalog.SonicBoom);
        await _service.AddAsync(TestCatalog.Warnado);

        var state = await _service.ClearAsync();

        Assert.Equal("7:100/0", _portal.Content);
        Assert.Empty(state.Figures);
    }

    [Fact]
    public async Task Requests_RunInTheOrderTheyWereMade()
    {
        _portal.Delay = TimeSpan.FromMilliseconds(5);

        await Task.WhenAll(
            _service.AddAsync(TestCatalog.Whirlwind),
            _service.PlaceAsync(TestCatalog.SonicBoom, 0),
            _service.ClearAsync(),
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
