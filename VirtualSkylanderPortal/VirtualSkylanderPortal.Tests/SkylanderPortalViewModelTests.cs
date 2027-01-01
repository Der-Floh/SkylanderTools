using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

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
    private readonly FakeSettingsService _settings = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly SkylanderPortalViewModel _viewModel;

    public SkylanderPortalViewModelTests()
    {
        _settings.Current.Controller.IsBackgroundInputExplained = true;
        _viewModel = CreateViewModel();
    }

    private IEnumerable<string?> ShownNames => _viewModel.Places.Select(place => place.Figure?.Name);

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
    public async Task TheFirstConnection_TellsHowToKeepTheGameStill()
    {
        _settings.Current.Controller.IsBackgroundInputExplained = false;

        await _viewModel.RefreshAsync();

        var notice = Assert.IsType<NoticeViewModel>(Assert.Single(_notifications.Notices));
        Assert.Equal("Fake connected", notice.Title);
        Assert.Contains("untick “Enable Background Input”", notice.Message, StringComparison.Ordinal);
        Assert.Empty(_notifications.Messages);

        await ReconnectAsync();
        Assert.Single(_notifications.Notices);
        Assert.Single(_notifications.Messages);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HowToKeepTheGameStill_IsToldUntilTheUserHasReadIt(bool isConfirmed)
    {
        _settings.Current.Controller.IsBackgroundInputExplained = false;
        await _viewModel.RefreshAsync();
        if (isConfirmed)
            _notifications.CloseNotice();
        _notifications.Notices.Clear();

        await CreateViewModel().RefreshAsync();

        Assert.Equal(isConfirmed, _notifications.Notices.Count == 0);
    }

    [Fact]
    public async Task Refresh_FollowsAnEmulatorThatIsClosed()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));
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

        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));

        Assert.Equal(["Error: cannot open file"], _notifications.Messages);
        Assert.All(_viewModel.Places, place => Assert.False(place.IsOccupied));
    }

    [Fact]
    public async Task Drop_OnAPlace_PutsTheFigureThere()
    {
        await _viewModel.DropAsync(new FigureSource(TestCatalog.Bash), _viewModel.Places[2]);

        Assert.Equal([null, null, "Bash", null], ShownNames);
    }

    [Fact]
    public async Task Drop_FromOnePlaceOnAnother_MovesTheFigure()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));

        await _viewModel.DropAsync(_viewModel.Places[0], _viewModel.Places[3]);

        Assert.Equal([null, null, null, "Bash"], ShownNames);
    }

    [Fact]
    public async Task Drop_OfAPlaceOnItself_ChangesNothing()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));

        await _viewModel.DropAsync(_viewModel.Places[0], _viewModel.Places[0]);

        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task Drop_OfAPlaceElsewhere_RemovesTheFigure()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));

        await _viewModel.DropAsync(_viewModel.Places[0], target: null);

        Assert.Empty(_portal.Content);
        Assert.Equal([null, null, null, null], ShownNames);
    }

    [Fact]
    public async Task Drop_OfACardElsewhere_ChangesNothing()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));

        await _viewModel.DropAsync(new FigureSource(TestCatalog.Warnado), target: null);

        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task Remove_IsOnlyPossibleForAnOccupiedPlace()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));
        Assert.True(_viewModel.Places[0].RemoveCommand.CanExecute(null));
        Assert.False(_viewModel.Places[1].RemoveCommand.CanExecute(null));

        await _viewModel.Places[0].RemoveCommand.ExecuteAsync(null);

        Assert.Empty(_portal.Content);
        Assert.False(_viewModel.Places[0].RemoveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Drop_OfAFigureFromAnotherFile_ExplainsWhyItStays()
    {
        _portal.Load(0, 4, 0);
        await _viewModel.RefreshAsync();

        await _viewModel.DropAsync(_viewModel.Places[0], _viewModel.Places[1]);

        Assert.Equal("Error: Bash was loaded from another file, so it can only be moved in Fake.", _notifications.Messages[^1]);
        Assert.Equal(["Bash", null, null, null], ShownNames);
    }

    [Fact]
    public async Task RemoveGames_WithoutAPortal_OnlyReportsAFailureIfThereWereFigures()
    {
        _portal.IsOnline = false;
        await _viewModel.RemoveGamesAsync([SkylanderGame.SpyrosAdventure]);
        Assert.Empty(_notifications.Messages);

        _portal.IsOnline = true;
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));
        _portal.IsOnline = false;
        await _viewModel.RemoveGamesAsync([SkylanderGame.SpyrosAdventure]);
        Assert.Single(_notifications.Messages);
    }

    [Fact]
    public async Task SwapForceFigure_IsNamedAfterBothHalves()
    {
        await ToggleHootLoopAsync();
        Assert.Equal(["Hoot Loop", null, null, null], ShownNames);
        Assert.True(_viewModel.HasSwapForceFigure);

        await _viewModel.DropAsync(new FigureSource(TestCatalog.FreeRangerTop, TestCatalog.FreeRangerBottom), _viewModel.Places[0], SwapForceHalf.Bottom);
        Assert.Equal(["Hoot Ranger", null, null, null], ShownNames);

        await ToggleHootLoopAsync();
        Assert.Equal([null, null, null, null], ShownNames);
        Assert.False(_viewModel.HasSwapForceFigure);
    }

    [Fact]
    public async Task ASingleHalf_IsShownAsWhatItIs()
    {
        _portal.Load(1, 1008, 0x2000);
        _portal.Load(6, 1001, 0x2000);

        await _viewModel.RefreshAsync();

        Assert.Equal([null, "Hoot Loop (Bottom)", "Free Ranger (Bottom)", null], ShownNames);
        Assert.Equal(["Pick a top half", "Swap the bottom half of Hoot Loop"], [_viewModel.Places[1].SwapTopLabel, _viewModel.Places[1].SwapBottomLabel]);
    }

    [Fact]
    public async Task Drop_OfAPlaceOntoAHalf_ExchangesTheHalves()
    {
        await ToggleHootLoopAsync();
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.FreeRangerTop, TestCatalog.FreeRangerBottom));

        await _viewModel.DropAsync(_viewModel.Places[1], _viewModel.Places[0], SwapForceHalf.Top);

        Assert.Equal(["Free Loop", "Hoot Ranger", null, null], ShownNames);
    }

    [Fact]
    public async Task DropHalf_OnlyExistsBetweenTwoSwapForceFigures()
    {
        await ToggleHootLoopAsync();
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));
        var freeRanger = new FigureSource(TestCatalog.FreeRangerTop, TestCatalog.FreeRangerBottom);
        var (hootLoop, bash, empty) = (_viewModel.Places[0], _viewModel.Places[1], _viewModel.Places[2]);

        Assert.Equal(SwapForceHalf.Top, hootLoop.FindDropHalf(freeRanger, isAboveCenter: true));
        Assert.Equal(SwapForceHalf.Bottom, hootLoop.FindDropHalf(freeRanger, isAboveCenter: false));
        Assert.All([hootLoop.FindDropHalf(bash, true), hootLoop.FindDropHalf(hootLoop, true), bash.FindDropHalf(freeRanger, true), empty.FindDropHalf(freeRanger, true)], Assert.Null);
    }

    [Fact]
    public async Task Swap_StartsWithAClickOnAHalfAndEndsWithTheNextOne()
    {
        await ToggleHootLoopAsync();
        var place = _viewModel.Places[0];

        place.SwapCommand.Execute(SwapForceHalf.Top);
        Assert.Equal("Pick a new top half for Hoot Loop", _viewModel.Swap?.Title);
        Assert.True(place.IsTopSwapped);

        place.SwapCommand.Execute(SwapForceHalf.Bottom);
        Assert.Equal("Pick a new bottom half for Hoot Loop", _viewModel.Swap?.Title);
        Assert.Equal((false, true), (place.IsTopSwapped, place.IsBottomSwapped));

        place.SwapCommand.Execute(SwapForceHalf.Bottom);
        Assert.False(_viewModel.IsSwapping);
        Assert.Null(place.SwappedHalf);
    }

    [Fact]
    public async Task Swap_LastsUntilTheFigureIsAnotherOne()
    {
        await ToggleHootLoopAsync();
        _viewModel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        await _viewModel.RefreshAsync();
        Assert.True(_viewModel.IsSwapping);

        _portal.NextFailure = "cannot open file";
        await _viewModel.Swap!.ToggleAsync(TestCatalog.Describe(TestCatalog.FreeRangerTop));
        Assert.True(_viewModel.IsSwapping);
        Assert.Contains("Error: cannot open file", _notifications.Messages);

        await _viewModel.RemoveGamesAsync([SkylanderGame.SwapForce]);
        Assert.False(_viewModel.IsSwapping);
        Assert.False(_viewModel.CancelSwapCommand.CanExecute(null));
    }

    [Fact]
    public async Task SwapNext_GoesThroughTheFiguresWithTheSameHalf()
    {
        _viewModel.SwapNext(SwapForceHalf.Top);
        Assert.Equal(["Warning: Put a SWAP Force figure on the portal to swap its halves."], _notifications.Messages);

        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.Bash));
        await ToggleHootLoopAsync();
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.FreeRangerTop, TestCatalog.FreeRangerBottom));

        Assert.Equal(
        [
            "Pick a new top half for Hoot Loop",
            "Pick a new bottom half for Hoot Loop",
            "Pick a new bottom half for Free Ranger",
            "Pick a new top half for Free Ranger",
            null,
        ], new[] { SwapForceHalf.Top, SwapForceHalf.Bottom, SwapForceHalf.Bottom, SwapForceHalf.Top, SwapForceHalf.Top }.Select(half =>
        {
            _viewModel.SwapNext(half);
            return _viewModel.Swap?.Title;
        }));
    }

    [Fact]
    public async Task APlace_IsNamedAfterWhoeverIsInside()
    {
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.DraftyDecanter));
        await _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.AirCrystalAngel));
        Assert.Equal(["Drafty Decanter", "Air Creation Crystal", null, null], _viewModel.Places.Select(place => place.Name));

        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalAngel, crystal => crystal.Nickname = "Stormfeather");
        await _viewModel.RefreshAsync();

        Assert.Equal(["The Gulper", "Stormfeather", null, null], _viewModel.Places.Select(place => place.Name));
        Assert.Equal("Take The Gulper off the portal", _viewModel.Places[0].RemoveLabel);
    }

    [Fact]
    public async Task ATrapFromAnotherFile_IsNotNamedAfterTheVillainInOurs()
    {
        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        _portal.Load(0, 212, 0x3006);

        await _viewModel.RefreshAsync();

        Assert.Equal("Drafty Decanter", _viewModel.Places[0].Name);
        Assert.Null(_viewModel.Places[0].Figure?.Details);
    }

    private SkylanderPortalViewModel CreateViewModel()
    {
        var contents = TestCatalog.CreateContents(_portal.Store);
        return new(_portal.CreateService(), TestCatalog.CreateFigures(_portal.Store, contents), contents, _settings, _notifications, NullLogger<SkylanderPortalViewModel>.Instance);
    }

    private async Task ReconnectAsync()
    {
        _portal.IsOnline = false;
        await _viewModel.RefreshAsync();
        _portal.IsOnline = true;
        await _viewModel.RefreshAsync();
    }

    private Task ToggleHootLoopAsync() => _viewModel.ToggleAsync(TestCatalog.Describe(TestCatalog.HootLoopTop, TestCatalog.HootLoopBottom));

    private sealed record FigureSource(FigureItem? Figure) : IFigureSource
    {
        public FigureSource(params IReadOnlyList<SkyObjectEntry> chips) : this(TestCatalog.Describe(chips)) { }

        public IRelayCommand EditCommand { get; } = new RelayCommand(() => { });
    }
}
