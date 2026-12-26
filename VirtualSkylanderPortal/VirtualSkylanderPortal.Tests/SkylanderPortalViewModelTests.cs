using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class SkylanderPortalViewModelTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly SkylanderPortalViewModel _viewModel;

    public SkylanderPortalViewModelTests()
        => _viewModel = new SkylanderPortalViewModel(
            new VirtualPortalService(new VirtualPortalSelector([_portal]), new FakeFigureStore(_portal), TestCatalog.Repository),
            TestCatalog.Figures,
            _notifications,
            NullLogger<SkylanderPortalViewModel>.Instance);

    private IEnumerable<string?> ShownNames => _viewModel.Slots.Select(slot => slot.Figure?.Name);

    [Fact]
    public async Task Refresh_ShowsTheFiguresThatAreAlreadyOnThePortal()
    {
        _portal.Load(1, 5, 0);
        _portal.Load(2, 9999, 0);

        await _viewModel.RefreshAsync();

        Assert.Equal([null, "Terrafin", "Unknown (ID 9999)", null], ShownNames);
        Assert.Equal("2 of 4", _viewModel.Summary);
        Assert.Equal("Fake connected", _viewModel.ConnectionText);
        Assert.StartsWith("Fake connected: ", Assert.Single(_notifications.Messages));
    }

    [Fact]
    public async Task Refresh_TellsWhenAPortalAppears()
    {
        Assert.False(_viewModel.IsOffline);
        _portal.IsOnline = false;
        await _viewModel.RefreshAsync();
        Assert.True(_viewModel.IsOffline);
        Assert.Empty(_notifications.Messages);

        _portal.IsOnline = true;
        await _viewModel.RefreshAsync();
        await _viewModel.RefreshAsync();
        Assert.False(_viewModel.IsOffline);
        Assert.Single(_notifications.Messages);
    }

    [Fact]
    public async Task Refresh_FollowsAnEmulatorThatIsClosed()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);
        await _viewModel.RefreshAsync();
        _portal.IsOnline = false;

        await _viewModel.RefreshAsync();

        Assert.Equal([null, null, null, null], ShownNames);
        Assert.Equal("Not connected", _viewModel.ConnectionText);
        Assert.Single(_notifications.Messages);
    }

    [Fact]
    public async Task RefusedFigure_IsReportedAndNotShown()
    {
        _portal.NextFailure = "cannot open file";

        await _viewModel.AddAsync(TestCatalog.Bash);

        Assert.Equal(["Error: cannot open file"], _notifications.Messages);
        Assert.All(_viewModel.Slots, slot => Assert.False(slot.IsOccupied));
    }

    [Fact]
    public async Task Drop_OnASlot_PlacesTheFigure()
    {
        await _viewModel.DropAsync(new FigureSource(TestCatalog.Bash), _viewModel.Slots[2]);

        Assert.Equal([null, null, "Bash", null], ShownNames);
    }

    [Fact]
    public async Task Drop_FromOneSlotOnAnother_MovesTheFigure()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);

        await _viewModel.DropAsync(_viewModel.Slots[0], _viewModel.Slots[3]);

        Assert.Equal([null, null, null, "Bash"], ShownNames);
    }

    [Fact]
    public async Task Drop_OfASlotOnItself_ChangesNothing()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);

        await _viewModel.DropAsync(_viewModel.Slots[0], _viewModel.Slots[0]);

        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task Drop_OfASlotElsewhere_RemovesTheFigure()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);

        await _viewModel.DropAsync(_viewModel.Slots[0], target: null);

        Assert.Empty(_portal.Content);
        Assert.Equal([null, null, null, null], ShownNames);
    }

    [Fact]
    public async Task Drop_OfACardElsewhere_ChangesNothing()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);

        await _viewModel.DropAsync(new FigureSource(TestCatalog.Warnado), target: null);

        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task Remove_IsOnlyPossibleForAnOccupiedSlot()
    {
        await _viewModel.AddAsync(TestCatalog.Bash);
        Assert.True(_viewModel.Slots[0].RemoveCommand.CanExecute(null));
        Assert.False(_viewModel.Slots[1].RemoveCommand.CanExecute(null));

        await _viewModel.Slots[0].RemoveCommand.ExecuteAsync(null);

        Assert.Empty(_portal.Content);
        Assert.False(_viewModel.Slots[0].RemoveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Drop_OfAFigureFromAnotherFile_ExplainsWhyItStays()
    {
        _portal.Load(0, 4, 0);
        await _viewModel.RefreshAsync();

        await _viewModel.DropAsync(_viewModel.Slots[0], _viewModel.Slots[1]);

        Assert.Equal("Error: Bash was loaded from another file, so it can only be moved in Fake.", _notifications.Messages[^1]);
        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task RemoveGame_WithoutAPortal_OnlyReportsAFailureIfThereWereFigures()
    {
        _portal.IsOnline = false;
        await _viewModel.RemoveGameAsync(SkylanderGame.SpyrosAdventure);
        Assert.Empty(_notifications.Messages);

        _portal.IsOnline = true;
        await _viewModel.AddAsync(TestCatalog.Bash);
        _portal.IsOnline = false;
        await _viewModel.RemoveGameAsync(SkylanderGame.SpyrosAdventure);
        Assert.Single(_notifications.Messages);
    }

    private sealed record FigureSource(FigureItem? Figure) : IFigureSource
    {
        public FigureSource(SkylanderTools.Common.Core.Data.Catalog.SkyObjectEntry entry)
            : this(TestCatalog.Figures.Describe(new LoadedFigure(0, (ushort)entry.Id!, (ushort)entry.VariantNumber!))) { }
    }
}
