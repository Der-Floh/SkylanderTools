using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

/// <content>SWAP Force figures, both halves of which are open as one figure.</content>
public sealed partial class FigureDocumentViewModelTests
{
    private SwapForceEditorViewModel SwapForceEditor => Assert.IsType<SwapForceEditorViewModel>(_viewModel.Editor);

    [AvaloniaTheory]
    [InlineData(TestFigures.HootLoopTop, TestFigures.FreeRangerBottom)]
    [InlineData(TestFigures.FreeRangerBottom, TestFigures.HootLoopTop)]
    public void HalvesOnThePortal_AreOneFigure(ushort first, ushort second)
    {
        ConnectPortal();
        PutOnPortal(first);
        PutOnPortal(second);

        var figure = Assert.Single(_viewModel.Figures);
        Assert.Equal(("Hoot Ranger", "Level 1", "2008+1001"), (figure.Info.Name, figure.Details, figure.Info.Picture));
        Assert.Equal("Magic and Air · Skylanders SWAP Force", figure.Info.Summary);
        Assert.Equal([SwapForceHalf.Top, SwapForceHalf.Bottom], SwapForceEditor.Halves.Select(half => half.Info.Half));
        Assert.Equal(["Hoot Loop", "Free Ranger"], SwapForceEditor.Halves.Select(half => half.Info.Name));
        Assert.Equal([null, "Spin"], SwapForceEditor.Halves.Select(half => half.Info.SwapSkill));
        Assert.Equal("0 of 12 bought", SwapForceEditor.UpgradeSummary);
        Assert.Null(SwapForceEditor.MissingHalf);
        Assert.True(_viewModel.HasBothHalves);
    }

    [AvaloniaFact]
    public async Task Export_WritesAFileForEveryHalf_EvenIfOneIsTakenOffMeanwhile()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        _files.BeforeSaving = () =>
        {
            if (_viewModel.HasBothHalves)
                TakeOffPortal(1);
            return Task.CompletedTask;
        };

        await _viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal(TestFigures.CreateDump(TestFigures.HootLoopTop), _files.Files["copies/Hoot Loop (Top).sky"]);
        Assert.Equal(TestFigures.CreateDump(TestFigures.FreeRangerBottom), _files.Files["copies/Free Ranger (Bottom).sky"]);
        Assert.Equal(["Exported to: copies/Hoot Loop (Top).sky and copies/Free Ranger (Bottom).sky"], _notifications.Messages);
    }

    [AvaloniaTheory]
    [InlineData(TestFigures.HootLoopTop, "Hoot Loop (Top)", 4)]
    [InlineData(TestFigures.HootLoopBottom, "Hoot Loop (Bottom)", 1)]
    public void SingleHalf_HasThePagesOfWhatItStores(ushort characterId, string name, int pageCount)
    {
        ConnectPortal();
        PutOnPortal(characterId);

        Assert.Equal(name, _viewModel.Info?.Name);
        Assert.Equal(pageCount, Enum.GetValues<EditorPage>().Count(page => SwapForceEditor.GetPage(page) is not null));
        Assert.Equal(pageCount > 1, SwapForceEditor.Level is not null);
        Assert.NotNull(SwapForceEditor.MissingHalf);
        Assert.False(_viewModel.HasBothHalves);
    }

    [AvaloniaFact]
    public void SeveralSwapForceFigures_ConsistOfTheHalvesThatCameTogether()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        PutOnPortal(TestFigures.Spyro);
        PutOnPortal(TestFigures.HootLoopBottom);
        PutOnPortal(TestFigures.FreeRangerTop);

        Assert.Equal(["Hoot Ranger", "Spyro", "Free Loop"], _viewModel.Figures.Select(figure => figure.Info.Name));
    }

    [AvaloniaFact]
    public void HalvesOfSeveralFigures_PreferTheirOwnCharacter()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerTop);
        PutOnPortal(TestFigures.HootLoopBottom);
        PutOnPortal(TestFigures.FreeRangerBottom);

        Assert.Equal(["Hoot Loop", "Free Ranger"], _viewModel.Figures.Select(figure => figure.Info.Name));
    }

    [AvaloniaFact]
    public void HalfThatIsSwapped_LeavesTheChangesOfTheOtherHalf()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        GetHalf(1).Nickname = "Windy";

        TakeOffPortal(0);
        Assert.Equal("Free Ranger (Bottom)", _viewModel.Info?.Name);
        PutOnPortal(TestFigures.FreeRangerTop);

        Assert.Equal("Free Ranger", _viewModel.Info?.Name);
        Assert.Equal("Windy", GetHalf(1).Nickname);
        Assert.True(_viewModel.HasChanges);
        Assert.Empty(_notifications.Messages);
    }

    [AvaloniaTheory]
    [InlineData("Hoot Loop (Top)", 0)]
    [InlineData("Hoot Ranger", 0, 1)]
    public void HalfWithChangesIsTakenOff_TellsTheUser(string expected, params int[] slots)
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        GetHalf(0).Gold = 5;

        TakeOffPortal(slots);

        Assert.Equal([$"Warning: {expected} is no longer on the portal, so its changes weren't saved."], _notifications.Messages);
        Assert.False(_viewModel.HasUnsavedChanges);
        Assert.Equal(2 - slots.Length, _viewModel.Figures.Count);
    }

    [AvaloniaFact]
    public async Task Save_WritesTheHalvesThatHaveChanges()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);

        GetHalf(1).Nickname = "Windy";
        await _viewModel.SaveCommand.ExecuteAsync(null);
        Assert.Equal([1], _portal.Written.Keys);
        Assert.Equal("Windy", ReadWritten(1).Nickname);
        Assert.False(_viewModel.HasChanges);

        GetHalf(0).Gold = 5;
        GetHalf(1).Nickname = "Breezy";
        await _viewModel.SaveCommand.ExecuteAsync(null);
        Assert.Equal((5, "Breezy"), (ReadWritten(0).Gold, ReadWritten(1).Nickname));
        Assert.False(_viewModel.HasChanges);
        Assert.All(_notifications.Messages, message => Assert.StartsWith("Saved: Figure written to the portal", message));
        Assert.Equal(2, _notifications.Messages.Count);
    }

    [AvaloniaFact]
    public async Task Save_ThatFails_KeepsTheChangesOfBothHalves()
    {
        _portal.WriteResult = new PortalWriteResult(false, "The figure was removed.");
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        GetHalf(0).Gold = 5;
        GetHalf(1).Nickname = "Windy";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(["Error: The figure was removed."], _notifications.Messages);
        Assert.All(_viewModel.Current!.Sessions, half => Assert.True(half.HasChanges));
    }

    [AvaloniaFact]
    public void Reset_RestoresBothHalves()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        GetHalf(0).Gold = 5;
        GetHalf(1).Nickname = "Windy";

        _viewModel.ResetCommand.Execute(null);

        Assert.Equal((0, null), (GetHalf(0).Gold, GetHalf(1).Nickname));
        Assert.False(_viewModel.HasChanges);
        Assert.Equal(_viewModel.Current!.Sessions.Select(half => half.Figure), SwapForceEditor.Halves.Select(half => half.Editor.Figure));
    }

    [AvaloniaFact]
    public void UpgradesAndLevel_FollowBothHalves()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);

        foreach (var half in SwapForceEditor.Halves)
            half.Editor.Upgrades.Base.Slots[0].ToggleCommand.Execute(null);
        GetHalf(0).Experience = 1000;

        Assert.Equal("2 of 12 bought", SwapForceEditor.UpgradeSummary);
        Assert.Equal("Level 2 · not saved", _viewModel.Current?.Details);
    }

    [AvaloniaTheory]
    [InlineData("top.sky", "bottom.sky")]
    [InlineData("bottom.sky", "top.sky")]
    public async Task FilesOfBothHalves_AreOpenedAndSavedTogether(params string[] paths)
    {
        AddHalfFiles();
        _files.PickedPaths = paths;

        await _viewModel.PickFileCommand.ExecuteAsync(null);
        Assert.Equal(("Hoot Ranger", "top.sky and bottom.sky"), (_viewModel.Info?.Name, _viewModel.LocationText));

        GetHalf(0).Gold = 5;
        GetHalf(1).Nickname = "Windy";
        await _viewModel.SaveCommand.ExecuteAsync(null);
        Assert.Equal((5, "Windy"), (Read("top.sky").Gold, Read("bottom.sky").Nickname));
        Assert.Equal(["Saved: Saved top.sky and bottom.sky"], _notifications.Messages);
    }

    [AvaloniaTheory]
    [InlineData("top.sky", "spyro.sky")]
    [InlineData("top.sky", "top.sky")]
    [InlineData("top.sky", "bottom.sky", "spyro.sky")]
    public async Task FilesThatDoNotFitTogether_StayClosed(params string[] paths)
    {
        AddHalfFiles();
        await _viewModel.OpenAsync("trap.sky");

        await _viewModel.OpenAsync(paths);

        Assert.IsType<TrapFile>(_viewModel.Figure);
        Assert.Equal(["Warning: Only the two halves of a SWAP Force figure can be opened together."], _notifications.Messages);
    }

    [AvaloniaTheory]
    [InlineData("top.sky", "Open the bottom half", "bottom.sky")]
    [InlineData("bottom.sky", "Open the top half", "top.sky")]
    public async Task MissingHalf_CanBeOpenedAsWell(string first, string action, string second)
    {
        AddHalfFiles();
        await _viewModel.OpenAsync(first);
        GetHalf(0).Nickname = "Windy";
        Assert.Equal(action, SwapForceEditor.MissingHalf?.ActionText);

        _files.PickedPaths = ["spyro.sky"];
        await PickMissingHalfAsync();
        Assert.Matches(@"^Warning: spyro\.sky isn't the (top|bottom) half of a SWAP Force figure\.$", Assert.Single(_notifications.Messages));

        _files.PickedPaths = [second];
        await PickMissingHalfAsync();
        Assert.Equal("Hoot Ranger", _viewModel.Info?.Name);
        Assert.Contains("Windy", SwapForceEditor.Halves.Select(half => half.Editor.Figure.Nickname));
        Assert.Empty(_dialogs.Questions);
    }

    [AvaloniaFact]
    public async Task PortalModeEnds_EachHalfIsSavedToAFileOfItsOwn()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopTop);
        PutOnPortal(TestFigures.FreeRangerBottom);
        GetHalf(0).Gold = 5;
        GetHalf(1).Nickname = "Windy";

        await _viewModel.TogglePortalModeCommand.ExecuteAsync(null);
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal((5, "Windy"), (Read("Hoot Loop (Top).sky").Gold, Read("Windy (Bottom).sky").Nickname));
        Assert.Equal("Hoot Loop (Top).sky and Windy (Bottom).sky", _viewModel.LocationText);
    }

    [AvaloniaFact]
    public void HalvesThatAreRead_ShowTheWholeFigureAtOnce()
    {
        ConnectPortal();

        Announce(TestFigures.FreeRangerBottom, TestFigures.HootLoopTop);
        Assert.Equal(("Reading Hoot Ranger…", "2008+1001"), (_viewModel.ReadingText, _viewModel.UnreadFigure?.Picture));

        PutOnPortal(TestFigures.FreeRangerBottom, TestFigures.HootLoopTop);
        Assert.Equal(("Hoot Ranger", "2008+1001"), (_viewModel.Info?.Name, _viewModel.Info?.Picture));
        Assert.Equal("Reading the top half…", SwapForceEditor.MissingHalf?.Text);
        Assert.False(_viewModel.HasBothHalves);

        PutOnPortal(TestFigures.HootLoopTop);
        Assert.Equal("Hoot Ranger", _viewModel.Info?.Name);
        Assert.Null(SwapForceEditor.MissingHalf);
        Assert.True(_viewModel.HasBothHalves);
    }

    [AvaloniaFact]
    public void HalfThatIsTakenOffBeforeItWasRead_IsMissingAgain()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.FreeRangerBottom, TestFigures.HootLoopTop);

        _portal.Report();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Free Ranger (Bottom)", _viewModel.Info?.Name);
        Assert.StartsWith("Only the bottom half is on the portal.", SwapForceEditor.MissingHalf?.Text);
    }

    [AvaloniaFact]
    public void HalfOfAnotherFigure_DoesNotTakeThePlaceOfOneThatIsStillRead()
    {
        ConnectPortal();

        PutOnPortal(TestFigures.HootLoopBottom, TestFigures.FreeRangerTop, TestFigures.HootLoopTop);
        Assert.Equal("Hoot Loop", _viewModel.Info?.Name);

        PutOnPortal(TestFigures.FreeRangerTop, TestFigures.HootLoopTop);
        Assert.Equal(["Hoot Loop", "Free Ranger (Top)"], _viewModel.Figures.Select(figure => figure.Info.Name));

        PutOnPortal(TestFigures.HootLoopTop);
        Assert.Equal([2, 1], _viewModel.Figures.Select(figure => figure.Sessions.Count));
    }

    [AvaloniaFact]
    public void MissingHalf_IsExpectedWhileAnUnknownFigureIsRead()
    {
        ConnectPortal();
        PutOnPortal(TestFigures.HootLoopBottom, [null]);
        Assert.Equal("Reading the other figure on the portal…", SwapForceEditor.MissingHalf?.Text);

        PutOnPortal(TestFigures.Spyro);
        Assert.StartsWith("Only the bottom half is on the portal.", SwapForceEditor.MissingHalf?.Text);
        Assert.Null(SwapForceEditor.MissingHalf?.ActionText);
    }

    private SkylanderFile GetHalf(int index) => SwapForceEditor.Halves[index].Editor.Figure;

    private void AddHalfFiles()
    {
        _files.Files["top.sky"] = TestFigures.CreateDump(TestFigures.HootLoopTop);
        _files.Files["bottom.sky"] = TestFigures.CreateDump(TestFigures.FreeRangerBottom);
    }

    private async Task PickMissingHalfAsync()
    {
        SwapForceEditor.MissingHalf!.Command!.Execute(null);
        await _viewModel.PickMissingHalfCommand.ExecutionTask!;
    }
}
