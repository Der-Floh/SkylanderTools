using Avalonia.Threading;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;
using SkylanderTools.Editor.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Editor.Tests;

[Collection(UiCollection.Name)]
public sealed class MainViewModelTests : ILauncherService
{
    private readonly UiSession _ui;
    private readonly FakeFigureFileService _files = new();
    private readonly FakePortalConnectionService _portal = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly MainViewModel _viewModel;

    public MainViewModelTests(UiSession ui)
    {
        _ui = ui;
        _files.Files["spyro.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        _files.Files["trap.sky"] = TestFigures.CreateDump(TestFigures.BitersBane);
        _viewModel = new MainViewModel(
            TestFigures.Serializer, _files, TestFigures.Catalog, new FigureEditorFactory(TestFigures.Catalog),
            this, _portal, _notifications, NullLogger<MainViewModel>.Instance);
    }

    Task ILauncherService.OpenUrlAsync(string url) => Task.CompletedTask;

    Task ILauncherService.RevealFileAsync(string path) => Task.CompletedTask;

    private SkylanderFile Skylander => Assert.IsType<SkylanderFile>(_viewModel.Figure);

    [Fact]
    public async Task Open_ShowsTheFigureWithoutChanges()
    {
        await _viewModel.OpenAsync("spyro.sky");

        Assert.Equal("Skylander Editor - Spyro", _viewModel.Title);
        Assert.IsType<SkylanderEditorViewModel>(_viewModel.Editor);
        Assert.False(_viewModel.HasChanges);
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Open_OfAMissingFile_KeepsTheCurrentFigureAndItsFile()
    {
        await _viewModel.OpenAsync("spyro.sky");

        await _viewModel.OpenAsync("missing.sky");
        Skylander.Gold = 5;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Error: File not found: missing.sky", _notifications.Messages[0]);
        Assert.Equal(5, Read("spyro.sky").Gold);
        Assert.Equal(2, _files.Files.Count);
    }

    [Fact]
    public async Task Save_WritesTheChangesAndNothingIsLeftToSave()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 1234;
        Assert.True(_viewModel.HasChanges);

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1234, Read("spyro.sky").Gold);
        Assert.False(_viewModel.HasChanges);
    }

    [Fact]
    public async Task Edits_DuringASave_AreNotTakenForSaved()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 1;
        _files.BeforeSaving = () =>
        {
            Skylander.Gold = 2;
            return Task.CompletedTask;
        };

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1, Read("spyro.sky").Gold);
        Assert.True(_viewModel.HasChanges);
    }

    [Fact]
    public async Task Save_BuildsOnTheLastOne_SoItNeverOverwritesIt()
    {
        await _viewModel.OpenAsync("spyro.sky");
        var dumps = new List<byte[]>();
        for (ushort gold = 1; gold <= 3; gold++)
        {
            Skylander.Gold = gold;
            await _viewModel.SaveCommand.ExecuteAsync(null);
            dumps.Add(_files.Files["spyro.sky"]);
        }

        const int secondCopy = 0x24 * 16;
        Assert.Equal(dumps[0].Take(secondCopy), dumps[1].Take(secondCopy));
        Assert.Equal(dumps[1].Skip(secondCopy), dumps[2].Skip(secondCopy));
        Assert.Equal(3, Read("spyro.sky").Gold);
    }

    [Fact]
    public async Task Save_WhileAnotherFigureIsOpened_DoesNotAffectThatOne()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 5;
        _files.BeforeSaving = () => _viewModel.OpenAsync("trap.sky");

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(5, Read("spyro.sky").Gold);
        Assert.IsType<TrapFile>(_viewModel.Figure);
        Assert.False(_viewModel.HasChanges);
    }

    [Fact]
    public async Task Save_OfACorruptedFigure_RepairsItForGood()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 5;
        await _viewModel.SaveCommand.ExecuteAsync(null);
        _files.Files["spyro.sky"][0x0A * 16] ^= 0xFF;
        await _viewModel.OpenAsync("spyro.sky");
        Assert.True(_viewModel.Info?.IsCorrupted);

        Skylander.Gold = 6;
        await _viewModel.SaveCommand.ExecuteAsync(null);
        Skylander.Gold = 7;
        _viewModel.ResetCommand.Execute(null);

        Assert.False(_viewModel.Info?.IsCorrupted);
        Assert.Equal(6, Read("spyro.sky").Gold);
    }

    [Fact]
    public async Task UndoingAnEdit_LeavesNothingToSave()
    {
        await _viewModel.OpenAsync("spyro.sky");
        var gold = Skylander.Gold;

        Skylander.Gold = 77;
        Assert.True(_viewModel.HasChanges);
        Skylander.Gold = gold;

        Assert.False(_viewModel.HasChanges);
    }

    [Fact]
    public async Task Reset_RestoresTheSavedFigure()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Nickname = "Purple";
        await _viewModel.SaveCommand.ExecuteAsync(null);
        Skylander.Nickname = "Orange";

        _viewModel.ResetCommand.Execute(null);

        Assert.Equal("Purple", Skylander.Nickname);
        Assert.False(_viewModel.HasChanges);
    }

    [Fact]
    public async Task ReplacedVillain_MovesIntoTheCacheOnce()
    {
        await _viewModel.OpenAsync("trap.sky");
        var trap = Assert.IsType<TrapFile>(_viewModel.Figure);
        trap.ActiveVillain.VillainId = 1;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        trap.ActiveVillain.VillainId = 2;
        await _viewModel.SaveCommand.ExecuteAsync(null);
        trap.ActiveVillain.Evolved = true;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        var saved = Assert.IsType<TrapFile>(TestFigures.Serializer.Deserialize(_files.Files["trap.sky"]));
        Assert.Equal(2, saved.ActiveVillain.VillainId);
        Assert.Equal([1, 0, 0, 0, 0], saved.CachedVillains.Select(villain => (int)villain.VillainId));
        Assert.Equal(2, saved.UniqueVillainsCaptured);
    }

    [Fact]
    public async Task ReplacedVillain_StaysOutOfTheCacheIfTheSaveFails()
    {
        await _viewModel.OpenAsync("trap.sky");
        var trap = Assert.IsType<TrapFile>(_viewModel.Figure);
        trap.ActiveVillain.VillainId = 1;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        trap.ActiveVillain.VillainId = 2;
        _files.BeforeSaving = () => throw new IOException("Disk full");
        await _viewModel.SaveCommand.ExecuteAsync(null);
        trap.ActiveVillain.VillainId = 1;

        Assert.Equal("Error: Disk full", _notifications.Messages[^1]);
        Assert.False(_viewModel.HasChanges);
        Assert.All(trap.CachedVillains, villain => Assert.Equal(0, villain.VillainId));
    }

    [Fact]
    public async Task ReplacedVillain_IsCachedTheWayItWasLastSaved()
    {
        await _viewModel.OpenAsync("trap.sky");
        var trap = Assert.IsType<TrapFile>(_viewModel.Figure);
        trap.ActiveVillain.VillainId = 1;
        await _viewModel.SaveCommand.ExecuteAsync(null);
        trap.ActiveVillain.Evolved = true;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        trap.ActiveVillain.VillainId = 2;
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(trap.CachedVillains[0].Evolved);
    }

    [Fact]
    public Task PortalMode_ShowsTheFigureOnThePortal() => _ui.RunAsync(async () =>
    {
        await _viewModel.OpenAsync("trap.sky");
        ConnectPortal();
        Assert.False(_viewModel.HasFigure);
        Assert.False(_viewModel.PickFileCommand.CanExecute(null));

        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Assert.Equal("Skylander Editor - Spyro", _viewModel.Title);

        PlaceOnPortal(null);
        Assert.Equal("Skylander Editor", _viewModel.Title);
        Assert.Null(_viewModel.Editor);

        _viewModel.IsPortalMode = false;
        Assert.False(_portal.IsStarted);
    });

    [Fact]
    public Task PortalMode_SavesToThePortal() => _ui.RunAsync(async () =>
    {
        ConnectPortal();
        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Skylander.Gold = 99;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(99, Assert.IsType<SkylanderFile>(TestFigures.Serializer.Deserialize(_portal.Written!)).Gold);
        Assert.False(_viewModel.HasChanges);
        Assert.Equal(0, Read("spyro.sky").Gold);
    });

    [Fact]
    public Task PortalMode_KeepsTheChangesIfWritingFails() => _ui.RunAsync(async () =>
    {
        _portal.WriteResult = new PortalWriteResult(false, "The figure was removed.");
        ConnectPortal();
        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Skylander.Gold = 99;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["Error: The figure was removed."], _notifications.Messages);
        Assert.True(_viewModel.HasChanges);
    });

    [Fact]
    public Task PortalMode_WithoutAPortal_EndsAndKeepsTheOpenFigure() => _ui.RunAsync(async () =>
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 99;
        _viewModel.IsPortalMode = true;

        _portal.Connect(false);
        Dispatcher.UIThread.RunJobs();

        Assert.False(_viewModel.IsPortalMode);
        Assert.Single(_notifications.Messages);
        Assert.Equal(99, Skylander.Gold);
        Assert.True(_viewModel.HasChanges);
    });

    private void ConnectPortal()
    {
        _viewModel.IsPortalMode = true;
        _portal.Connect(true);
        Dispatcher.UIThread.RunJobs();
    }

    private void PlaceOnPortal(byte[]? dump)
    {
        _portal.Place(dump);
        Dispatcher.UIThread.RunJobs();
    }

    private SkylanderFile Read(string path) => Assert.IsType<SkylanderFile>(TestFigures.Serializer.Deserialize(_files.Files[path]));
}
