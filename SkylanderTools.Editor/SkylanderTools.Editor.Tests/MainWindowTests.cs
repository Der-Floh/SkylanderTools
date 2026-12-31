using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Controls;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;
using SkylanderTools.Editor.Views;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class MainWindowTests
{
    private readonly FakeFigureFileService _files = new();

    [AvaloniaFact]
    public Task ShowingAFigure_DoesNotChangeIt() => RunAsync(async (window, viewModel, services) =>
    {
        ushort[][] figures = [[TestFigures.Spyro], [TestFigures.HootLoopTop, TestFigures.FreeRangerBottom], [TestFigures.BlastZoneTop], [TestFigures.FreeRangerBottom],
            [TestFigures.Chopscotch], [TestFigures.JetStream], [TestFigures.BitersBane], [TestFigures.MagicCrystal], [TestFigures.AnvilRain]];
        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;

        foreach (var chips in figures)
        {
            await OpenAsync(viewModel, chips);
            foreach (var item in viewModel.Pages.Navigation.Items.Where(item => item.IsAvailable))
            {
                viewModel.Pages.Navigation.Selected = item;
                Dispatcher.UIThread.RunJobs();
                foreach (var group in GetVisible<ToggleButton>(window).Where(button => button.DataContext is AppearanceGroupViewModel).ToList())
                    group.IsChecked = true;
                Dispatcher.UIThread.RunJobs();

                Assert.False(viewModel.Document.HasChanges, $"Showing the page {item.Page} of figure {string.Join(" and ", chips)} changed it.");
                Assert.All(GetVisible<ComboBox>(window), box => Assert.NotNull(box.SelectedItem));
            }
        }
    });

    [AvaloniaFact]
    public Task OpeningOneFigureAfterAnother_LeavesNoBindingWithoutAValue() => RunAsync(async (_, viewModel, services) =>
    {
        ushort[][] figures = [[TestFigures.Spyro], [TestFigures.HootLoopTop, TestFigures.FreeRangerBottom], [TestFigures.FreeRangerBottom],
            [TestFigures.JetStream], [TestFigures.BitersBane], [TestFigures.MagicCrystal], [TestFigures.AnvilRain], [TestFigures.Spyro]];
        using var log = new BindingLog();

        foreach (var chips in figures)
            await OpenAsync(viewModel, chips);
        var portal = ConnectPortal(viewModel, services);
        PutOnPortal(portal, TestFigures.HootLoopTop, TestFigures.FreeRangerBottom, TestFigures.Spyro);
        portal.TakeOff(0, 1, 2);
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(log.Warnings);
    });

    [AvaloniaFact]
    public Task ScrollingWithTheMouseWheel_DoesNotChangeAFigure() => RunAsync(async (window, viewModel, services) =>
    {
        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;

        foreach (var characterId in new[] { TestFigures.Spyro, TestFigures.JetStream, TestFigures.BitersBane, TestFigures.MagicCrystal })
        {
            await OpenAsync(viewModel, characterId);
            var fields = GetVisible<Control>(window).Where(control => control is ComboBox or NumericUpDown or CalendarDatePicker or TimePicker or NumberSlider).ToList();
            Assert.NotEmpty(fields);
            foreach (var field in fields)
            {
                field.BringIntoView();
                (field.Focusable ? field : field.GetVisualDescendants().OfType<Control>().First(control => control.Focusable)).Focus();
                Dispatcher.UIThread.RunJobs();
                window.MouseWheel(GetBounds(field, window).Center, new Vector(0, 1));
                window.MouseWheel(GetBounds(field, window).Center, new Vector(0, -1));
                window.MouseWheel(GetBounds(field, window).Center, new Vector(0, -1));

                Assert.False(viewModel.Document.HasChanges, $"Scrolling across a {field.GetType().Name} changed figure {characterId}.");
            }
        }
    });

    [AvaloniaFact]
    public Task ShowingATrapAfterAnotherOne_KeepsValuesTheCatalogDoesNotKnow() => RunAsync(async (window, viewModel, _) =>
    {
        var trap = TestFigures.Create<TrapFile>(TestFigures.BitersBane);
        foreach (var villain in trap.CachedVillains.Prepend(trap.ActiveVillain))
            (villain.VillainId, villain.Hat, villain.Trinket) = (200, 250, 240);
        await OpenAsync(viewModel, TestFigures.BitersBane);
        _files.Files["trap.sky"] = TestFigures.Serializer.Serialize(trap);
        await viewModel.Document.OpenAsync("trap.sky");
        Dispatcher.UIThread.RunJobs();
        Assert.False(viewModel.Document.HasChanges);

        var slots = GetVisible<ListBox>(window).Single(box => box.SelectedItem is TrappedVillainViewModel);
        for (var slot = TrapFile.CachedVillainCount - 1; slot >= 0; slot--)
        {
            slots.SelectedIndex = slot;
            Dispatcher.UIThread.RunJobs();
            Assert.False(viewModel.Document.HasChanges);
        }
    });

    [AvaloniaFact]
    public Task EnterInANumberField_OnlyConfirmsTheNumber() => RunAsync(async (window, viewModel, services) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);

        Type(window, GetField(window, "Gold"), "4321");

        Assert.Equal(4321, Assert.IsType<SkylanderFile>(viewModel.Document.Figure).Gold);
        Assert.False(services.GetRequiredService<AdvancedModeViewModel>().IsOn);
        Assert.True(viewModel.Document.HasChanges);
    });

    [AvaloniaFact]
    public Task Keys_DoTheSameAsTheButtons() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.HootLoopTop);
        _files.Files["picked.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        _files.PickedPaths = ["picked.sky"];
        Press(window, PhysicalKey.O);
        Assert.Equal("Spyro", viewModel.Document.Info?.Name);

        var gold = GetField(window, "Gold");
        gold.Focus();
        gold.SelectAll();
        window.KeyTextInput("4321");
        Press(window, PhysicalKey.S, RawInputModifiers.Shift);
        Assert.Equal(4321, ReadGold("copies/picked.sky"));
        Assert.Equal(0, ReadGold("picked.sky"));
        Press(window, PhysicalKey.S);
        Assert.Equal(4321, ReadGold("picked.sky"));

        Press(window, PhysicalKey.P);
        Assert.True(viewModel.Document.IsPortalMode);

        static void Press(MainWindow window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPressQwerty(key, RawInputModifiers.Control | modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        int ReadGold(string path) => Assert.IsType<SkylanderFile>(TestFigures.Serializer.Deserialize(_files.Files[path])).Gold;
    });

    [AvaloniaFact]
    public Task AnEmptiedNumberField_ShowsItsValueAgain() => RunAsync(async (window, viewModel, services) =>
    {
        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;
        await OpenAsync(viewModel, TestFigures.Spyro);
        var time = GetField(window, "Time on portal (seconds)");
        Type(window, time, "77");

        time.SelectAll();
        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.True(string.IsNullOrEmpty(time.Text));
        GetField(window, "Nickname").Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("77", time.Text);
        Assert.Equal(77u, Assert.IsType<SkylanderFile>(viewModel.Document.Figure).TimeOnPortalSeconds);
        Type(window, time, "78");
        Assert.Equal(78u, Assert.IsType<SkylanderFile>(viewModel.Document.Figure).TimeOnPortalSeconds);
    });

    [AvaloniaFact]
    public Task DraggingTheExperience_ChangesTheLevelAndTheRing() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        var figure = Assert.IsType<SkylanderFile>(viewModel.Document.Figure);
        var slider = GetNumberSlider(window, "Experience").GetVisualDescendants().OfType<Slider>().Single();
        var ring = GetVisible<Arc>(window).Single();
        Assert.Equal((1, 0), (figure.Level, ring.SweepAngle));

        Click(window, slider);
        Assert.InRange(figure.Level, 5, 6);
        Assert.Equal(viewModel.Document.Editor!.Level!.RingAngle, ring.SweepAngle);
        Assert.True(viewModel.Document.HasChanges);

        window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
        Assert.Equal((10, 360), (figure.Level, ring.SweepAngle));
    });

    [AvaloniaFact]
    public Task AdvancedMode_OpensTheLevelsAndHatsOfLaterGames() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.HotHead);
        var editor = Assert.IsType<SkylanderEditorViewModel>(viewModel.Document.Editor);
        AssertLimits(lastLevel: 15, "98,535", "89 hats · more in Advanced mode");

        Click(window, GetVisible<SettingSwitch>(window).Single());
        AssertLimits(lastLevel: 20, "199,535", "266 hats");
        var laterHat = editor.Hat.Options[^1];
        editor.Hat.Selected = laterHat;

        Click(window, GetVisible<SettingSwitch>(window).Single());
        Assert.Equal((20, 199535u), (editor.Figure.Level, editor.Figure.Experience));
        Assert.Equal(laterHat, GetVisible<ComboBox>(window).Single().SelectedItem);
        ShowPage(viewModel, EditorPage.Figure);
        Assert.Contains("Above level 15, the highest in Giants", GetTexts(window));
        Assert.Contains("98,535", GetTexts(window));

        void AssertLimits(int lastLevel, string maxExperience, string hats)
        {
            ShowPage(viewModel, EditorPage.Figure);
            GetNumberSlider(window, "Experience").GetVisualDescendants().OfType<Slider>().Single().Focus();
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(lastLevel, editor.Figure.Level);
            Assert.Contains(maxExperience, GetTexts(window));

            ShowPage(viewModel, EditorPage.Hats);
            Assert.Contains(hats, GetTexts(window));
            Assert.Same(editor.Hat.Selected, GetVisible<ComboBox>(window).Single().SelectedItem);
        }
    });

    [AvaloniaFact]
    public Task Quests_HaveSlidersOnlyInAdvancedMode() => RunAsync(async (window, viewModel, services) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        viewModel.Pages.Navigation.Selected = viewModel.Pages.Navigation.Items.Single(item => item.Page == EditorPage.Quests);
        Dispatcher.UIThread.RunJobs();
        var quests = GetVisible<QuestsView>(window).Single();
        Assert.Empty(GetVisible<NumberSlider>(quests));
        Assert.Empty(GetVisible<ToggleSwitch>(quests));

        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(10, GetVisible<NumberSlider>(quests).Count());
        Assert.Equal(8, GetVisible<ToggleSwitch>(quests).Count());

        Type(window, GetField(window, "Monster Masher"), "250");
        Assert.Equal(250, Assert.IsType<SkylanderFile>(viewModel.Document.Figure).MonsterMasherProgress);
    });

    [AvaloniaFact]
    public Task AdvancedMode_StaysOnWhileAFigureWithoutItIsOpen() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        Click(window, GetVisible<SettingSwitch>(window).Single());

        await OpenAsync(viewModel, TestFigures.AnvilRain);
        Assert.Empty(GetVisible<SettingSwitch>(window));

        await OpenAsync(viewModel, TestFigures.Spyro);
        Assert.True(GetVisible<SettingSwitch>(window).Single().IsChecked);
    });

    [AvaloniaTheory]
    [InlineData(1280)]
    [InlineData(420)]
    public Task ClickOnAnUpgrade_BuysItAndTakesItBack(double windowWidth) => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        window.Width = windowWidth;
        Dispatcher.UIThread.RunJobs();
        var button = GetVisible<Button>(window).Single(button => button.DataContext is UpgradeSlotViewModel { Name: "Stun Charge" });
        button.BringIntoView();
        Dispatcher.UIThread.RunJobs();

        Click(window, button);
        Assert.Contains("unlocked", button.Classes);

        Click(window, button);
        Assert.DoesNotContain("unlocked", button.Classes);
    });

    [AvaloniaFact]
    public Task ClickInTheNavigation_ShowsThePage() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);

        Click(window, GetVisible<NavigationRailItem>(window).Single(item => item.Label == "Challenges"));

        Assert.Single(GetVisible<HeroicChallengesView>(window));
        Assert.Empty(GetVisible<NavigationBarItem>(window));
    });

    [AvaloniaFact]
    public Task NarrowWindow_MovesTheNavigationToTheBottomAndThePanelToTheTop() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);

        window.Width = 420;
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(GetVisible<NavigationRailItem>(window));
        Click(window, GetVisible<NavigationBarItem>(window).Single(item => item.Label == "Quests"));
        var panel = GetVisible<FigurePanelView>(window).Single();
        var quests = GetVisible<QuestsView>(window).Single();
        Assert.True(GetBounds(panel, window).Bottom <= GetBounds(quests, window).Top);
        Assert.InRange(GetBounds(panel, window).Width, 400, 420);
    });

    [AvaloniaFact]
    public Task HatPage_PutsTheHatOn() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        ShowPage(viewModel, EditorPage.Hats);
        var tiles = GetVisible<RadioButton>(window).ToList();
        Assert.InRange(tiles.Count, 20, 100);
        Assert.True(tiles[0].IsChecked);

        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Classes.Contains("search")).Focus();
        window.KeyTextInput("cowboy");
        Dispatcher.UIThread.RunJobs();
        Click(window, GetVisible<RadioButton>(window).Single());

        var editor = Assert.IsType<SkylanderEditorViewModel>(viewModel.Document.Editor);
        Assert.Equal("Cowboy Hat", editor.Hat.Selected?.Name);
        Assert.True(viewModel.Document.HasChanges);
        Assert.Same(editor.Hat.Selected, GetVisible<ComboBox>(window).Single().SelectedItem);

        viewModel.Document.ResetCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        ShowPage(viewModel, EditorPage.Hats);
        Assert.Equal("No Hat", Assert.Single(GetVisible<RadioButton>(window), tile => tile.IsChecked == true).GetVisualDescendants().OfType<TextBlock>().Single().Text);
        Assert.False(viewModel.Document.HasChanges);
    });

    [AvaloniaFact]
    public Task AnotherHatDesign_KeepsTheChosenHats() => RunAsync(async (window, viewModel, _) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        var skylander = Assert.IsType<SkylanderEditorViewModel>(viewModel.Document.Editor);
        skylander.Hat.Selected = skylander.Hat.Options[5];
        ChooseHatDesign(HatDesign.Original);
        ShowPage(viewModel, EditorPage.Hats);
        Assert.Equal("Hat/Original/5.webp", GetHat().Picture);
        Assert.Equal(5, GetVisible<RadioButton>(window).Index().Single(tile => tile.Item.IsChecked == true).Index);

        viewModel.Document.ResetCommand.Execute(null);
        await OpenAsync(viewModel, TestFigures.BitersBane);
        var trap = Assert.IsType<TrapEditorViewModel>(viewModel.Document.Editor);
        trap.ActiveVillain.Type.Selected = trap.ActiveVillain.Type.Options[1];
        trap.ActiveVillain.Hat.Selected = trap.ActiveVillain.Hat.Options[7];
        ChooseHatDesign(HatDesign.Newest);
        ShowPage(viewModel, EditorPage.Figure);
        Assert.Equal("Hat/7.webp", GetHat().Picture);
        Assert.All(GetVisible<ComboBox>(window), dropdown => Assert.NotNull(dropdown.SelectedItem));

        void ChooseHatDesign(HatDesign design)
        {
            ShowPage(viewModel, EditorPage.Settings);
            viewModel.Pages.Settings.SelectedHatDesign = viewModel.Pages.Settings.HatDesigns.Single(choice => choice.Value == design);
        }

        FigureOption GetHat() => GetVisible<ComboBox>(window).Select(dropdown => dropdown.SelectedItem).OfType<FigureOption>()
            .First(option => option.Picture?.StartsWith("Hat/", StringComparison.Ordinal) == true);
    });

    [AvaloniaTheory]
    [InlineData(1280, 4)]
    [InlineData(420, 2)]
    public Task ModsPage_PutsTheModOnTheVehicle(int windowWidth, int expectedColumns) => RunAsync(async (window, viewModel, _) =>
    {
        window.Width = windowWidth;
        await OpenAsync(viewModel, TestFigures.JetStream);
        Click(window, GetVisible<PageLink>(window).Single(link => link.Title == "Mods"));
        var tiles = GetVisible<RadioButton>(window).ToList();
        Assert.Equal(12, tiles.Count);
        Assert.Equal([0, 4, 8], tiles.Index().Where(tile => tile.Item.IsChecked == true).Select(tile => tile.Index));
        Assert.Equal(expectedColumns, tiles.Count(tile => GetBounds(tile, window).Top == GetBounds(tiles[0], window).Top));

        Click(window, tiles[1]);
        Assert.Equal([1, 4, 8], tiles.Index().Where(tile => tile.Item.IsChecked == true).Select(tile => tile.Index));
        Assert.Equal(1, Assert.IsType<VehicleEditorViewModel>(viewModel.Document.Editor).Figure.PerformanceMod);
        Assert.True(viewModel.Document.HasChanges);
    });

    [AvaloniaTheory]
    [InlineData(1280)]
    [InlineData(420)]
    public Task APage_IsAsItWasLeftWhenItIsShownAgain(int windowWidth) => RunAsync(async (window, viewModel, services) =>
    {
        window.Width = windowWidth;
        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;
        await OpenAsync(viewModel, TestFigures.Spyro);
        ShowPage(viewModel, EditorPage.Hats);
        Click(window, GetVisible<FilterChip>(window).Single(chip => Equals(chip.Content, "Trap Team")));
        GetPageScroller(window).Offset = new Vector(0, 700);
        Dispatcher.UIThread.RunJobs();
        var hats = GetVisible<RadioButton>(window).Select(tile => tile.DataContext).ToList();

        ShowPage(viewModel, EditorPage.Challenges);
        Assert.Empty(GetVisible<HatsView>(window));
        Assert.Equal(0, GetPageScroller(window).Offset.Y);
        GetPageScroller(window).Offset = new Vector(0, 300);
        ShowPage(viewModel, EditorPage.Hats);
        Assert.Equal(700, GetPageScroller(window).Offset.Y);
        Assert.Equal(hats, GetVisible<RadioButton>(window).Select(tile => tile.DataContext));
        ShowPage(viewModel, EditorPage.Challenges);
        Assert.Equal(300, GetPageScroller(window).Offset.Y);
        Assert.False(viewModel.Document.HasChanges);

        await OpenAsync(viewModel, TestFigures.Chopscotch);
        ShowPage(viewModel, EditorPage.Hats);
        Assert.Equal(0, GetPageScroller(window).Offset.Y);
        Assert.Contains("266 hats", GetVisible<TextBlock>(window).Select(text => text.Text));
    });

    [AvaloniaFact]
    public Task TheIcons_ShowTheOpenFigure() => RunAsync(async (window, viewModel, _) =>
    {
        PictureCache.Store = new SinglePixelPictureStore();
        var appIcon = window.Icon;
        var images = GetVisible<Panel>(window).Single(panel => panel.Classes.Contains("app-icon")).Children;
        var figureImage = Assert.IsType<AssetImage>(images[1]);
        Assert.NotNull(appIcon);
        Assert.True(images[0].IsVisible);

        await OpenAsync(viewModel, TestFigures.Spyro);
        while (window.Icon == appIcon)
            await Task.Delay(10, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();

        Assert.False(images[0].IsVisible);
        Assert.Equal(viewModel.Document.Info!.Picture, figureImage.Picture);
        Assert.NotNull(figureImage.Source);

        var icon = window.Icon;
        window.SetRenderScaling(1.5);
        Dispatcher.UIThread.RunJobs();
        Assert.NotEqual(icon, window.Icon);
        PictureCache.Store = null;
    });

    [AvaloniaFact]
    public Task EverythingToClick_HasTheHandCursor() => RunAsync(async (window, viewModel, services) =>
    {
        services.GetRequiredService<AdvancedModeViewModel>().IsOn = true;
        Assert.Empty(HandCursorCheck.FindOtherCursors(window));
        ushort[][] figures = [[TestFigures.Spyro], [TestFigures.HootLoopTop, TestFigures.FreeRangerBottom], [TestFigures.FreeRangerBottom],
            [TestFigures.JetStream], [TestFigures.BitersBane], [TestFigures.MagicCrystal]];
        foreach (var chips in figures)
        {
            await OpenAsync(viewModel, chips);
            foreach (var item in viewModel.Pages.Navigation.Items.Where(item => item.IsAvailable))
            {
                viewModel.Pages.Navigation.Selected = item;
                Dispatcher.UIThread.RunJobs();
                Assert.Empty(HandCursorCheck.FindOtherCursors(window));
            }
        }
    });

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ClosingWithUnsavedChanges_AsksFirst(bool isConfirmed) => RunAsync(async (window, viewModel, services) =>
    {
        await OpenAsync(viewModel, TestFigures.Spyro);
        Assert.IsType<SkylanderFile>(viewModel.Document.Figure).Gold = 5;
        var dialogs = services.GetRequiredService<IDialogService>();
        var isClosed = false;
        window.Closed += (_, _) => isClosed = true;

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.False(isClosed);
        var dialog = GetVisible<ConfirmDialogView>(window).Single();
        Assert.Contains(GetVisible<Button>(dialog), button => button.IsFocused);

        window.KeyPressQwerty(isConfirmed ? PhysicalKey.Tab : PhysicalKey.Escape, RawInputModifiers.None);
        if (isConfirmed)
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        while (dialogs.Current is not null)
            await Task.Delay(10, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(isConfirmed, isClosed);
    });

    [AvaloniaTheory]
    [InlineData(1280)]
    [InlineData(420)]
    public Task SwapForceFigure_ShowsBothHalvesOnOnePage(int windowWidth) => RunAsync(async (window, viewModel, _) =>
    {
        window.Width = windowWidth;
        await OpenAsync(viewModel, TestFigures.HootLoopTop, TestFigures.FreeRangerBottom);
        var halves = Assert.IsType<SwapForceEditorViewModel>(viewModel.Document.Editor).Halves;

        var trees = GetVisible<UpgradeTreeView>(window).ToList();
        Assert.Equal(halves.Select(half => half.Editor.Upgrades), trees.Select(tree => tree.DataContext));
        Assert.True(GetBounds(trees[0], window).Bottom < GetBounds(trees[1], window).Top);
        Assert.Equal(2, GetVisible<PlayTimesView>(window).Count());
        Assert.Equal(["Top half", "Bottom half", "Top half", "Bottom half", "Top half", "Bottom half"], GetTexts(window).Where(text => text?.EndsWith(" half", StringComparison.Ordinal) == true));

        var nicknames = GetVisible<LabeledField>(window).Where(field => field.Label == "Nickname").Select(field => field.GetVisualDescendants().OfType<TextBox>().Single()).ToList();
        Assert.Equal(GetBounds(nicknames[0], window).Top, GetBounds(nicknames[1], window).Top);
        Type(window, nicknames[1], "Windy");
        Assert.Equal([null, "Windy"], halves.Select(half => half.Editor.Figure.Nickname));

        var upgrade = GetVisible<Button>(trees[1]).First();
        upgrade.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        Click(window, upgrade);
        Assert.Equal(["1 of 12 bought", "0 of 6 bought", "1 of 6 bought"], GetTexts(window).Where(text => text?.EndsWith(" bought", StringComparison.Ordinal) == true));
    });

    [AvaloniaTheory]
    [InlineData(1280)]
    [InlineData(420)]
    public Task SingleHalf_LooksLikeAnyOtherFigure(int windowWidth) => RunAsync(async (window, viewModel, _) =>
    {
        window.Width = windowWidth;
        await OpenAsync(viewModel, TestFigures.FreeRangerBottom);

        Assert.Single(GetVisible<UpgradeTreeView>(window));
        Assert.Single(GetTexts(window), "0 of 6 bought");
        Assert.DoesNotContain("Bottom half", GetTexts(window));
        Assert.Empty(GetVisible<ComboBox>(window));
        Assert.Contains("Open the top half", GetVisible<Button>(window).Select(button => button.Content));
        Assert.Equal([EditorPage.Figure, EditorPage.Settings], viewModel.Pages.Navigation.Items.Where(item => item.IsAvailable).Select(item => item.Page));
        Assert.Equal(windowWidth > 1000, GetTexts(window).Contains("Skylanders SWAP Force"));
    });

    [AvaloniaFact]
    public Task SeveralFiguresOnThePortal_CanBeChosen() => RunAsync((window, viewModel, services) =>
    {
        var portal = ConnectPortal(viewModel, services);
        PutOnPortal(portal, TestFigures.Spyro);
        Assert.Empty(GetVisible<FigurePickerView>(window));

        PutOnPortal(portal, TestFigures.HotHead, TestFigures.AnvilRain);
        var figures = GetVisible<ListBoxItem>(GetVisible<FigurePickerView>(window).Single()).ToList();
        Assert.Equal([true, false, false], figures.Select(figure => figure.IsSelected));

        ShowPage(viewModel, EditorPage.Hats);
        Click(window, figures[1]);
        Assert.Equal("Hot Head", viewModel.Document.Info?.Name);
        Assert.Equal(EditorPage.Hats, viewModel.Pages.Navigation.Page);

        Click(window, figures[2]);
        Assert.Equal("Anvil Rain", viewModel.Document.Info?.Name);
        Assert.Equal(EditorPage.Figure, viewModel.Pages.Navigation.Page);

        ShowPage(viewModel, EditorPage.Settings);
        Assert.Empty(GetVisible<FigurePickerView>(window));

        portal.TakeOff(0, 1);
        ShowPage(viewModel, EditorPage.Figure);
        Assert.Empty(GetVisible<FigurePickerView>(window));
        return Task.CompletedTask;
    });

    private async Task RunAsync(Func<MainWindow, MainViewModel, IServiceProvider, Task> test)
    {
        using var services = TestServices.Create(_files);
        var viewModel = services.GetRequiredService<MainViewModel>();
        var window = ActivatorUtilities.CreateInstance<MainWindow>(services);
        window.Content = ActivatorUtilities.CreateInstance<AppContainer>(services, new MainView { DataContext = viewModel });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await test(window, viewModel, services);
        viewModel.Document.ResetCommand.Execute(null);
        window.Close();
    }

    private async Task OpenAsync(MainViewModel viewModel, params ushort[] characterIds)
    {
        foreach (var characterId in characterIds)
            _files.Files[$"{characterId}.sky"] = TestFigures.CreateDump(characterId);
        await viewModel.Document.OpenAsync([.. characterIds.Select(characterId => $"{characterId}.sky")]);
        Dispatcher.UIThread.RunJobs();
    }

    private static void ShowPage(MainViewModel viewModel, EditorPage page)
    {
        viewModel.Pages.Navigation.GoTo(page);
        Dispatcher.UIThread.RunJobs();
    }

    private static FakePortalConnectionService ConnectPortal(MainViewModel viewModel, IServiceProvider services)
    {
        var portal = (FakePortalConnectionService)services.GetRequiredService<IPortalConnectionService>();
        viewModel.Document.IsPortalMode = true;
        portal.Connect(true);
        Dispatcher.UIThread.RunJobs();
        return portal;
    }

    private static void PutOnPortal(FakePortalConnectionService portal, params ushort[] characterIds)
    {
        foreach (var characterId in characterIds)
            portal.Put(TestFigures.CreateDump(characterId));
        Dispatcher.UIThread.RunJobs();
    }

    // Around the page in the narrow layout, and in the page otherwise.
    private static ScrollViewer GetPageScroller(MainWindow window)
        => GetVisible<ScrollViewer>(window).Last(scroller => scroller.Extent.Height > scroller.Viewport.Height);

    private static IEnumerable<T> GetVisible<T>(Visual root) where T : Visual
        => root.GetVisualDescendants().OfType<T>().Where(visual => visual.IsEffectivelyVisible);

    private static IEnumerable<string?> GetTexts(Visual root) => GetVisible<TextBlock>(root).Select(text => text.Text);

    private static Rect GetBounds(Visual visual, Visual window) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);

    private static TextBox GetField(MainWindow window, string label)
    {
        Visual field = GetVisible<LabeledField>(window).SingleOrDefault(field => field.Label == label) is { } labeled ? labeled : GetNumberSlider(window, label);
        return field.GetVisualDescendants().OfType<TextBox>().Single();
    }

    private static NumberSlider GetNumberSlider(MainWindow window, string label) => GetVisible<NumberSlider>(window).Single(slider => slider.Label == label);

    private static void Type(MainWindow window, TextBox textBox, string text)
    {
        textBox.Focus();
        textBox.SelectAll();
        window.KeyTextInput(text);
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(MainWindow window, Visual visual)
    {
        var center = visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
