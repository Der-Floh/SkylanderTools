using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.FocusServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Editor.ViewModels.Editors;
using SkylanderTools.Editor.Views;

using VirtualSkylanderPortal.Extensions;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Views;

using Xunit;

using MainView = VirtualSkylanderPortal.Views.MainView;
using MainViewModel = VirtualSkylanderPortal.ViewModels.MainViewModel;
using MainWindow = VirtualSkylanderPortal.Views.MainWindow;

namespace VirtualSkylanderPortal.Tests;

/// <summary>Editing the figures of the app, whose files really exist here.</summary>
public sealed partial class FigureEditingTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeControllerService _controller = new();
    private readonly FakeWindowFocusService _focus = new();

    public void Dispose()
    {
        _portal.Dispose();
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [AvaloniaFact]
    public Task AFigureOnThePortal_IsOffWhileItIsEdited() => RunAsync(async (window, store) =>
    {
        var card = ShowCard(window, SkylanderGame.Imaginators, TestCatalog.AirCrystalAngel);
        await card.ToggleCommand.ExecuteAsync(null);
        Assert.Equal("0:682/20994", _portal.Content);

        card.EditCommand.Execute(null);
        await WaitUntil(() => Editing(window).IsOpen);
        Assert.Empty(_portal.Content);
        Assert.StartsWith("This figure is off the portal", Editing(window).Pages.Notice, StringComparison.Ordinal);
        Assert.Equal((0, 1), (CountVisible<SkylanderItemView>(window), CountVisible<EditorPagesView>(window)));

        ((CreationCrystalFile)Editing(window).Document.Figure!).Nickname = "Stormfeather";
        await Editing(window).Document.SaveCommand.ExecuteAsync(null);
        Assert.Equal("Stormfeather", ((CreationCrystalFile)store.Read(store.GetChips(TestCatalog.AirCrystalAngel)[0])!).Nickname);

        await Editing(window).CloseCommand.ExecuteAsync(null);
        Assert.Equal("0:682/20994", _portal.Content);
        Assert.Equal(("Stormfeather", true, "Stormfeather"), (card.Figure.Name, card.IsPlaced, ViewModel(window).Portal.Places[0].Name));
        Assert.Equal(0, CountVisible<EditorPagesView>(window));
        Assert.Empty(_dialogs.Questions);
        Assert.Equal(["Saved: Saved Air Creation Crystal (Angel).sky"], _notifications.Messages);
    });

    [AvaloniaFact]
    public Task AFigureThatIsStillBeingPlaced_IsOffWhileItIsEdited() => RunAsync(async (window, _) =>
    {
        var card = ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        _portal.Delay = TimeSpan.FromMilliseconds(50);

        var placing = card.ToggleCommand.ExecuteAsync(null);
        card.EditCommand.Execute(null);
        await placing;
        await WaitUntil(() => Editing(window).IsOpen);

        Assert.Empty(_portal.Content);
        Assert.NotNull(Editing(window).Pages.Notice);
    });

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public Task AFigure_StaysOffThePortalIfItsCardIsClickedWhileTheEditorOpens(bool wasOnThePortal) => RunAsync(async (window, _) =>
    {
        var card = ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        if (wasOnThePortal)
            await card.ToggleCommand.ExecuteAsync(null);
        _portal.Delay = TimeSpan.FromMilliseconds(50);

        card.EditCommand.Execute(null);
        await WaitUntil(() => _portal.Content.Length == 0);
        await card.ToggleCommand.ExecuteAsync(null);
        await WaitUntil(() => Editing(window).IsOpen);

        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task AFigure_StaysOffThePortalIfItIsDroppedThereWhenTheEditorIsOpen() => RunAsync(async (window, _) =>
    {
        ShowCards(window, SkylanderGame.TrapTeam);
        var card = window.GetVisualDescendants().OfType<SkylanderItemView>().First(card => card.IsEffectivelyVisible);
        var place = Center(window, window.GetVisualDescendants().OfType<SkylanderPortalView>().Single().GetVisualDescendants().OfType<Control>().First(control => control.DataContext is PortalPlaceViewModel));
        _portal.Delay = TimeSpan.FromMilliseconds(50);

        ((SkylanderItemViewModel)card.DataContext!).EditCommand.Execute(null);
        window.MouseDown(Center(window, card), MouseButton.Left);
        window.MouseMove(place, RawInputModifiers.LeftMouseButton);
        await WaitUntil(() => Editing(window).IsOpen);
        window.MouseUp(place, MouseButton.Left);
        await ViewModel(window).Portal.RefreshAsync();

        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task AfterTheEmulatorWasClosed_FiguresCanStillBeEdited() => RunAsync(async (window, _) =>
    {
        _portal.IsOnline = false;

        await EditAsync(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);

        Assert.Null(Editing(window).Pages.Notice);
        Assert.Empty(_notifications.Messages);
    });

    [AvaloniaFact]
    public Task WithoutAnEmulator_TheEditorOpensRightAway() => RunAsync(async (window, _) =>
    {
        _portal.IsOnline = false;
        await ViewModel(window).Portal.RefreshAsync();
        _portal.Delay = TimeSpan.FromMinutes(1);

        ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter).EditCommand.Execute(null);

        await WaitUntil(() => Editing(window).IsOpen);
    });

    [AvaloniaFact]
    public Task AFigureThatIsNotOnThePortal_IsEditedWithoutANotice() => RunAsync(async (window, _) =>
    {
        await ShowCard(window, SkylanderGame.SpyrosAdventure, TestCatalog.Bash).ToggleCommand.ExecuteAsync(null);

        await EditAsync(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        var content = _portal.Content;
        Assert.Null(Editing(window).Pages.Notice);
        Assert.IsType<TrapEditorViewModel>(Editing(window).Pages.CurrentPage);

        await Editing(window).CloseAsync();
        Assert.Equal(content, _portal.Content);
    });

    [AvaloniaFact]
    public Task UnsavedChanges_AreOnlyDroppedAfterAQuestion() => RunAsync(async (window, store) =>
    {
        await ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter).ToggleCommand.ExecuteAsync(null);
        await EditAsync(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        ((TrapFile)Editing(window).Document.Figure!).ActiveVillain.VillainId = 9;

        _dialogs.Answer = false;
        Assert.False(await Editing(window).CloseAsync());
        Assert.True(Editing(window).IsOpen);
        Assert.Empty(_portal.Content);

        _dialogs.Answer = true;
        Assert.True(await Editing(window).CloseAsync());
        Assert.Equal("0:212/12294", _portal.Content);
        Assert.True(((TrapFile)store.Read(store.GetChips(TestCatalog.DraftyDecanter)[0])!).ActiveVillain.IsEmpty);
        Assert.Equal(2, _dialogs.Questions.Count);
    });

    [AvaloniaFact]
    public Task FiguresThatShareAHalf_AreAllOffWhileItIsEdited() => RunAsync(async (window, store) =>
    {
        ShowCards(window, SkylanderGame.SwapForce);
        var portal = ViewModel(window).Portal;
        await portal.ToggleAsync(Describe(store, TestCatalog.HootLoopTop, TestCatalog.FreeRangerBottom));
        await portal.ToggleAsync(Describe(store, TestCatalog.Bash));
        await portal.ToggleAsync(Describe(store, TestCatalog.FreeRangerTop, TestCatalog.HootLoopBottom));
        var content = _portal.Content;

        await EditAsync(window, SkylanderGame.SwapForce, TestCatalog.HootLoopTop);
        Assert.Equal("1:4/0", _portal.Content);
        Assert.True(Assert.IsType<SwapForceEditorViewModel>(Editing(window).Document.Editor).IsWhole);

        await Editing(window).CloseAsync();
        Assert.Equal(content, _portal.Content);
        Assert.Equal(["Hoot Ranger", "Bash", "Free Loop", null], portal.Places.Select(place => place.Name));
    });

    [AvaloniaFact]
    public Task ASingleHalfOnThePortal_IsEditedWithoutAskingForAFile() => RunAsync(async (window, store) =>
    {
        await _portal.PlaceAsync(store.Prepare(store.GetChips(TestCatalog.HootLoopTop)[0]), 0, TestContext.Current.CancellationToken);
        await ViewModel(window).Portal.RefreshAsync();

        ViewModel(window).Portal.Places[0].EditCommand.Execute(null);
        await WaitUntil(() => Editing(window).IsOpen);

        Assert.Equal(new MissingHalfViewModel("This is only the top half. The bottom half has upgrades of its own."), Assert.IsType<SwapForceEditorViewModel>(Editing(window).Document.Editor).MissingHalf);
    });

    [AvaloniaFact]
    public Task FiguresThatCantBeEdited_TellWhy() => RunAsync(async (window, store) =>
    {
        _portal.Load(0, 4, 0);
        await ViewModel(window).Portal.RefreshAsync();
        ViewModel(window).Portal.Places[0].EditCommand.Execute(null);

        ShowCards(window, SkylanderGame.SpyrosAdventure).First(card => card.Entry is ItemEntry).EditCommand.Execute(null);

        using (FakeVirtualPortal.Lock(store.Prepare(store.GetChips(TestCatalog.SonicBoom)[0])))
            await Editing(window).OpenAsync(Describe(store, TestCatalog.SonicBoom));

        await ViewModel(window).Portal.ToggleAsync(Describe(store, TestCatalog.Warnado));
        _portal.NextFailure = "slot is stuck";
        await Editing(window).OpenAsync(Describe(store, TestCatalog.Warnado));

        Assert.Equal(
        [
            "Warning: Bash was loaded from another file, so it can't be edited here.",
            "Warning: Anvil Rain stores nothing that can be changed.",
            "Error: Sonic Boom is loaded in Fake, so it can’t be edited. Take it off there first.",
            "Error: slot is stuck",
        ], _notifications.Messages);
        Assert.False(Editing(window).IsOpen);
        Assert.Equal("0:4/0 1:2/0", _portal.Content);
    });

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public Task AFigure_ComesBackWhereverThereIsRoom(bool isEmulatorGone) => RunAsync(async (window, _) =>
    {
        await ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter).ToggleCommand.ExecuteAsync(null);
        await EditAsync(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        _portal.Load(0, 4, 0);
        _portal.IsOnline = !isEmulatorGone;
        await ViewModel(window).Portal.RefreshAsync();

        await Editing(window).CloseAsync();

        Assert.Equal(isEmulatorGone ? "0:4/0" : "0:4/0 1:212/12294", _portal.Content);
        Assert.Empty(_notifications.Messages);
    });

    [AvaloniaFact]
    public Task WhileAFigureIsOnItsWay_NoneCanBeOpened() => RunAsync(async (window, _) =>
    {
        var card = ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        await card.ToggleCommand.ExecuteAsync(null);
        _portal.Delay = TimeSpan.FromMilliseconds(20);

        card.EditCommand.Execute(null);
        card.EditCommand.Execute(null);
        await WaitUntil(() => Editing(window).IsOpen);
        Assert.NotNull(Editing(window).Pages.Notice);

        var closing = Editing(window).CloseAsync();
        card.EditCommand.Execute(null);
        await closing;
        Assert.Equal((false, "0:212/12294"), (Editing(window).IsOpen, _portal.Content));
        Assert.Empty(_notifications.Messages);
    });

    [AvaloniaFact]
    public Task CtrlE_EditsTheFigureUnderThePointerOrWithTheFocus() => RunAsync(async (window, _) =>
    {
        ShowCards(window, SkylanderGame.TrapTeam);
        var cards = window.GetVisualDescendants().OfType<SkylanderItemView>().Where(card => card.IsEffectivelyVisible).Take(3).ToList();
        window.MouseMove(Center(window, cards[1]));
        await PressCtrlEAsync(window, cards[1]);
        await LeaveWithEscapeAsync(window);

        cards[2].GetVisualDescendants().OfType<Button>().First().Focus(NavigationMethod.Tab);
        await PressCtrlEAsync(window, cards[2]);
        await LeaveWithEscapeAsync(window);
        Assert.Contains((Visual)window.FocusManager!.GetFocusedElement()!, cards[2].GetVisualDescendants());

        await ViewModel(window).Portal.ToggleAsync(((SkylanderItemViewModel)cards[0].DataContext!).Figure);
        Dispatcher.UIThread.RunJobs();
        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Classes.Contains("search")).Focus();
        window.MouseMove(Center(window, window.GetVisualDescendants().OfType<SkylanderPortalView>().Single().GetVisualDescendants().OfType<Control>().First(control => control.DataContext is PortalPlaceViewModel { IsOccupied: true })));
        await PressCtrlEAsync(window, cards[0]);
    });

    [AvaloniaFact]
    public Task ClosingTheWindow_LeadsBackToTheFiguresFirst() => RunAsync(async (window, _) =>
    {
        await ShowCard(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter).ToggleCommand.ExecuteAsync(null);
        await EditAsync(window, SkylanderGame.TrapTeam, TestCatalog.DraftyDecanter);
        ((TrapFile)Editing(window).Document.Figure!).ActiveVillain.VillainId = 9;

        _dialogs.Answer = false;
        window.Close();
        await WaitUntil(() => _dialogs.Questions.Count == 1);
        Assert.True(window.IsVisible);

        _dialogs.Answer = true;
        window.Close();
        await WaitUntil(() => !window.IsVisible);
        Assert.Equal("0:212/12294", _portal.Content);
    });

    [AvaloniaFact]
    public Task TheMenuOfACard_OffersToEditTheFigureButNotToEditHalvesToPickFrom() => RunAsync(async (window, _) =>
    {
        await ShowCard(window, SkylanderGame.SwapForce, TestCatalog.HootLoopTop).ToggleCommand.ExecuteAsync(null);
        Assert.Equal(["Put on the portal", "Edit", "Add another"], OpenFirstMenu(window));

        ViewModel(window).Portal.Places[0].SwapCommand.Execute(SwapForceHalf.Bottom);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Take this half"], OpenFirstMenu(window));
    });

    [AvaloniaFact]
    public Task FurtherFiguresOfTheSameKind_CanBeEditedAndDeleted() => RunAsync(async (window, store) =>
    {
        var card = ShowCard(window, SkylanderGame.SpyrosAdventure, TestCatalog.Whirlwind);
        await card.AddAnotherCommand.ExecuteAsync(null);
        await card.ToggleCommand.ExecuteAsync(null);
        var second = store.GetChips(TestCatalog.Whirlwind)[1];
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Take off the portal", "Edit", "Add another", "Delete"], OpenFirstMenu(window));

        await Editing(window).OpenAsync(card.Figure);
        Assert.Empty(_portal.Content);
        ((SkylanderFile)Editing(window).Document.Figure!).Nickname = "Breeze";
        await Editing(window).Document.SaveCommand.ExecuteAsync(null);
        await Editing(window).CloseAsync();
        Assert.Equal((second.File, "(Breeze) · Level 1"), (_portal.OpenFiles[0], card.Figure.Subtitle));

        await card.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(_portal.Content);
        Assert.Equal((false, "Level 1"), (File.Exists(second.File), card.Figure.Subtitle));
    });

    [AvaloniaFact]
    public Task AFigureThatIsStillBeingPlaced_IsTakenOffBeforeItIsDeleted() => RunAsync(async (window, _) =>
    {
        var card = ShowCard(window, SkylanderGame.SpyrosAdventure, TestCatalog.Whirlwind);
        await card.AddAnotherCommand.ExecuteAsync(null);
        var file = card.Figure.Chip!.File;
        _portal.Delay = TimeSpan.FromMilliseconds(50);

        var placing = card.ToggleCommand.ExecuteAsync(null);
        await card.DeleteCommand.ExecuteAsync(null);
        await placing;

        Assert.Empty(_portal.Content);
        Assert.False(File.Exists(file));
    });

    [AvaloniaFact]
    public Task TheVariantMenu_KnowsFiguresThatWereAddedAfterItWasOpened() => RunAsync(async (window, _) =>
    {
        ShowCards(window, SkylanderGame.TrapTeam);
        var view = window.GetVisualDescendants().OfType<SkylanderItemView>().First(view => view.IsEffectivelyVisible && ((SkylanderItemViewModel)view.DataContext!).HasVariants);
        var card = (SkylanderItemViewModel)view.DataContext!;
        var flyout = view.GetVisualDescendants().OfType<IconButton>().Single().Flyout!;
        Assert.Equal(card.Variants, OpenMenu());

        await card.AddAnotherCommand.ExecuteAsync(null);
        Assert.Equal(card.Variants, OpenMenu());

        IReadOnlyList<object?> OpenMenu()
        {
            flyout.ShowAt(view);
            Dispatcher.UIThread.RunJobs();
            var variants = window.GetVisualDescendants().OfType<MenuItem>().Select(item => item.DataContext).ToList();
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
            return variants;
        }
    });

    [AvaloniaFact]
    public Task FilesThatTheUserPutsIntoTheFolder_ShowUpWhenTheWindowIsUsedAgain() => RunAsync(async (window, store) =>
    {
        var card = ShowCard(window, SkylanderGame.SpyrosAdventure, TestCatalog.Whirlwind);

        // The app looks for files when it starts, and that search must not be the one that finds these.
        await ViewModel(window).Figures.RefreshAsync();
        store.Prepare(card.Figure.Chip!);
        Directory.CreateDirectory(Path.Combine(_folder, "Mine"));
        File.Copy(card.Figure.Chip!.File!, Path.Combine(_folder, "Mine", "Whirlwind (L).sky"));

        var other = new Window();
        other.Show();
        other.Activate();
        Dispatcher.UIThread.RunJobs();
        Assert.False(card.HasVariants);

        window.Activate();
        await WaitUntil(() => card.HasVariants);
        Assert.Equal(["Base · Level 1", "Base (L) · Level 1"], card.Variants.Select(variant => variant.Label));
        other.Close();
    });

    [AvaloniaFact]
    public Task TheSettings_ShowTheFolderWithTheFigures() => RunAsync((window, store) =>
    {
        ViewModel(window).OpenSettingsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        var card = window.GetVisualDescendants().OfType<FigureFolderView>().Single();
        Assert.Contains(_folder, card.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));
        Assert.Equal(["Open folder", "Choose another folder", "Import", "Export"], card.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible).Select(button => button.Content));
        return Task.CompletedTask;
    });

    private async Task RunAsync(Func<MainWindow, IVirtualFigureStore, Task> test, IDialogService? dialogs = null)
    {
        using var services = new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddVirtualPortalServices()
            .AddSingleton<ISkylanderRepository>(TestCatalog.Repository)
            .AddSingleton<IAppDataStore, MemoryAppDataStore>()
            .AddSingleton<IPictureStore, EmptyPictureStore>()
            .AddSingleton(new VirtualFigureStoreOptions(_folder))
            .AddSingleton<IVirtualPortalService>(provider => _portal.CreateService(provider.GetRequiredService<IVirtualFigureStore>()))
            .AddSingleton<INotificationService>(_notifications)
            .AddSingleton(dialogs ?? _dialogs)
            .AddSingleton<IControllerService>(_controller)
            .AddSingleton<IWindowFocusService>(_focus)
            .BuildServiceProvider();

        var window = ActivatorUtilities.CreateInstance<MainWindow>(services);
        window.Content = ActivatorUtilities.CreateInstance<AppContainer>(services, new MainView { DataContext = window.DataContext });
        (window.Width, window.Height) = (1190, 890);
        window.Show();
        await ViewModel(window).Portal.RefreshAsync();
        _notifications.Messages.Clear();

        await test(window, services.GetRequiredService<IVirtualFigureStore>());

        _dialogs.Answer = true;
        await Editing(window).CloseAsync();
        window.Close();
    }

    private static FigureItem Describe(IVirtualFigureStore store, params IReadOnlyList<SkyObjectEntry> entries) => TestCatalog.Describe(entries.Select(entry => store.GetChips(entry)[0]));

    private static MainViewModel ViewModel(MainWindow window) => (MainViewModel)window.DataContext!;

    private static FigureEditingViewModel Editing(MainWindow window) => ViewModel(window).Editing;

    private static IReadOnlyList<SkylanderItemViewModel> ShowCards(MainWindow window, SkylanderGame game)
    {
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(item => item.Info.Game == game);
        Dispatcher.UIThread.RunJobs();
        return ViewModel(window).Figures.Current.VisibleItems;
    }

    private static SkylanderItemViewModel ShowCard(MainWindow window, SkylanderGame game, SkyObjectEntry entry)
    {
        var card = ShowCards(window, game).Single(card => card.Variants.Any(variant => variant.Figure.Chips.Any(chip => chip.Entry == entry)));
        card.Variants.Single(variant => variant.Figure.Chips.Any(chip => chip.Entry == entry)).ChooseCommand.Execute(null);
        return card;
    }

    private static async Task EditAsync(MainWindow window, SkylanderGame game, SkyObjectEntry entry)
    {
        await Editing(window).OpenAsync(ShowCard(window, game, entry).Figure);
        Assert.True(Editing(window).IsOpen);
    }

    private static async Task PressCtrlEAsync(MainWindow window, SkylanderItemView card)
    {
        window.KeyPressQwerty(PhysicalKey.E, RawInputModifiers.Control);
        await WaitUntil(() => Editing(window).IsOpen);
        Assert.Equal(((SkylanderItemViewModel)card.DataContext!).Entry, Editing(window).Document.Figure!.Entry);
    }

    private static async Task LeaveWithEscapeAsync(MainWindow window)
    {
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        await WaitUntil(() => !Editing(window).IsOpen);
    }

    private static IEnumerable<object?> OpenFirstMenu(MainWindow window)
    {
        var button = window.GetVisualDescendants().OfType<SkylanderItemView>().First(card => card.IsEffectivelyVisible).GetVisualDescendants().OfType<Button>().First();
        button.ContextMenu!.Open(button);
        Dispatcher.UIThread.RunJobs();
        var headers = button.ContextMenu.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header).ToList();
        button.ContextMenu.Close();
        return headers;
    }

    private static int CountVisible<TView>(MainWindow window) where TView : Control
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<TView>().Count(view => view.IsEffectivelyVisible);
    }

    /// <summary>Waits for the view models, and then lets the view catch up with them.</summary>
    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 500 && !condition(); attempt++)
            await Task.Delay(10, TestContext.Current.CancellationToken);
        Assert.True(condition());
        Dispatcher.UIThread.RunJobs();
    }

    private static Point Center(MainWindow window, Visual visual) => visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;
}
