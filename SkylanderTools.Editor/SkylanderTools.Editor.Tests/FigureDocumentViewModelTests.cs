using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class FigureDocumentViewModelTests
{
    private readonly FakeFigureFileService _files = new();
    private readonly FakePortalConnectionService _portal = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeClipboardService _clipboard = new();
    private readonly FigureDocumentViewModel _viewModel;

    public FigureDocumentViewModelTests()
    {
        _files.Files["spyro.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        _files.Files["trap.sky"] = TestFigures.CreateDump(TestFigures.BitersBane);
        _viewModel = new FigureDocumentViewModel(
            TestFigures.Serializer, _files, TestFigures.Catalog, new FigureEditorFactory(TestFigures.Catalog, new AdvancedModeViewModel()),
            new FakeLauncherService(), _clipboard, _dialogs, _portal, _notifications, NullLogger<FigureDocumentViewModel>.Instance);
    }

    private SkylanderFile Skylander => Assert.IsType<SkylanderFile>(_viewModel.Figure);

    [AvaloniaFact]
    public async Task Open_ShowsTheFigureWithoutChanges()
    {
        await _viewModel.OpenAsync("spyro.sky");

        Assert.Equal("Spyro", _viewModel.Info?.Name);
        Assert.Equal("spyro.sky", _viewModel.LocationText);
        Assert.IsType<SkylanderEditorViewModel>(_viewModel.Editor);
        Assert.False(_viewModel.HasChanges);
        Assert.False(_viewModel.SaveCommand.CanExecute(null));
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public async Task Save_WritesTheChangesAndNothingIsLeftToSave()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 1234;
        Assert.True(_viewModel.HasChanges);
        Assert.Equal("spyro.sky · not saved yet", _viewModel.LocationText);

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1234, Read("spyro.sky").Gold);
        Assert.False(_viewModel.HasChanges);
        Assert.Equal("spyro.sky", _viewModel.LocationText);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Open_WithUnsavedChanges_AsksFirst(bool isConfirmed)
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 5;
        _dialogs.Answer = isConfirmed;

        await _viewModel.OpenAsync("trap.sky");

        Assert.Equal(["Spyro has changes that aren't saved yet."], _dialogs.Questions);
        Assert.Equal(isConfirmed, _viewModel.Figure is TrapFile);
        Assert.NotEqual(isConfirmed, _viewModel.HasChanges);
    }

    [AvaloniaFact]
    public async Task Open_WithoutChanges_DoesNotAsk()
    {
        await _viewModel.OpenAsync("spyro.sky");
        await _viewModel.OpenAsync("trap.sky");

        Assert.Empty(_dialogs.Questions);
        Assert.IsType<TrapFile>(_viewModel.Figure);
    }

    [AvaloniaFact]
    public async Task CopyWebCode_IsOnlyOfferedIfThereIsOne()
    {
        await _viewModel.OpenAsync("spyro.sky");
        Assert.False(_viewModel.CopyWebCodeCommand.CanExecute(null));

        const int tradingCardIdOffset = 0x14;
        _files.Files["spyro.sky"][tradingCardIdOffset] = 42;
        await _viewModel.OpenAsync("spyro.sky");
        await _viewModel.CopyWebCodeCommand.ExecuteAsync(null);

        Assert.Equal(_viewModel.Figure?.WebCode, _clipboard.Text);
        Assert.NotEqual("N/A", _clipboard.Text);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
    public async Task UndoingAnEdit_LeavesNothingToSave()
    {
        await _viewModel.OpenAsync("spyro.sky");
        var gold = Skylander.Gold;

        Skylander.Gold = 77;
        Assert.True(_viewModel.HasChanges);
        Skylander.Gold = gold;

        Assert.False(_viewModel.HasChanges);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
    public async Task PortalMode_ShowsTheFigureOnThePortal()
    {
        await _viewModel.OpenAsync("trap.sky");
        ConnectPortal();
        Assert.False(_viewModel.HasFigure);
        Assert.False(_viewModel.PickFileCommand.CanExecute(null));

        Assert.Equal("Portal connected", _viewModel.StatusText);

        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Assert.Equal("Spyro", _viewModel.Info?.Name);
        Assert.Equal("On the portal", _viewModel.LocationText);

        PlaceOnPortal(null);
        Assert.Null(_viewModel.Info);
        Assert.Null(_viewModel.Editor);

        _viewModel.IsPortalMode = false;
        Assert.False(_portal.IsStarted);
    }

    [AvaloniaFact]
    public async Task PortalMode_SavesToThePortal()
    {
        ConnectPortal();
        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Skylander.Gold = 99;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(99, Assert.IsType<SkylanderFile>(TestFigures.Serializer.Deserialize(_portal.Written!)).Gold);
        Assert.False(_viewModel.HasChanges);
        Assert.Equal(0, Read("spyro.sky").Gold);
    }

    [AvaloniaFact]
    public async Task PortalMode_KeepsTheChangesIfWritingFails()
    {
        _portal.WriteResult = new PortalWriteResult(false, "The figure was removed.");
        ConnectPortal();
        PlaceOnPortal(TestFigures.CreateDump(TestFigures.Spyro));
        Skylander.Gold = 99;

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["Error: The figure was removed."], _notifications.Messages);
        Assert.True(_viewModel.HasChanges);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PortalMode_WithUnsavedChanges_AsksFirst(bool isConfirmed)
    {
        await _viewModel.OpenAsync("spyro.sky");
        Skylander.Gold = 5;
        _dialogs.Answer = isConfirmed;

        await _viewModel.TogglePortalModeCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Questions);
        Assert.Equal(isConfirmed, _viewModel.IsPortalMode);
        Assert.Equal(isConfirmed, _portal.IsStarted);
    }

    [AvaloniaFact]
    public void PortalMode_KeepsLookingForAPortalThatWasDisconnected()
    {
        ConnectPortal();
        _portal.Connect(false);
        Dispatcher.UIThread.RunJobs();
        Assert.True(_viewModel.IsPortalMode);
        Assert.Equal("Looking for a portal…", _viewModel.StatusText);

        _portal.Connect(true);
        Dispatcher.UIThread.RunJobs();
        Assert.True(_viewModel.IsPortalConnected);
        Assert.Single(_notifications.Messages);
    }

    [AvaloniaFact]
    public async Task PortalMode_WithoutAPortal_EndsAndKeepsTheOpenFigure()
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
    }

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
