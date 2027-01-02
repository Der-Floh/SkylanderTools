using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;

using VirtualSkylanderPortal.Views;

using Xunit;

using MainWindow = VirtualSkylanderPortal.Views.MainWindow;

namespace VirtualSkylanderPortal.Tests;

public sealed partial class FigureEditingTests
{
    [AvaloniaFact]
    public Task AController_IsEnoughToEditAFigure() => RunAsync(async (window, store) =>
    {
        ShowCards(window, SkylanderGame.SpyrosAdventure);
        Perform(ControllerAction.TogglePortalMode, ControllerAction.MoveRight, ControllerAction.Confirm);
        await WaitUntil(() => _portal.Content == "0:1/0");

        Perform(ControllerAction.Edit);
        await WaitUntil(() => Editing(window).IsOpen);
        Assert.Empty(_portal.Content);
        Assert.Equal(["A Change", "◄ ► Less / more", "LB RB Page", "Y Save", "B Back"], GetKeyHints(window));

        Perform(ControllerAction.MoveRight, ControllerAction.MoveDown, ControllerAction.MoveRight);
        Perform(ControllerAction.Next, ControllerAction.MoveRight, ControllerAction.Confirm);
        Perform(ControllerAction.Edit);
        await WaitUntil(() => !Editing(window).Document.HasChanges);
        var saved = Assert.IsType<SkylanderFile>(store.Read(store.GetChips(TestCatalog.SonicBoom)[0]));
        Assert.Equal((1000u, 1000, true), (saved.Experience, saved.Gold, saved.HatEquipId != 0));

        Perform(ControllerAction.ExitPortalMode);
        await WaitUntil(() => !Editing(window).IsOpen);
        Assert.Equal("0:1/0", _portal.Content);
        Assert.Equal(TestCatalog.SonicBoom, ViewModel(window).Figures.Current.HighlightedItem?.Entry);
    });

    [AvaloniaFact]
    public Task AController_AnswersQuestions() => RunAsync(async (window, store) =>
    {
        await StartEditingAsync(window, SkylanderGame.SpyrosAdventure);
        Perform(ControllerAction.MoveRight, ControllerAction.ExitPortalMode);
        Assert.Equal(1, CountVisible<ConfirmDialogView>(window));

        Perform(ControllerAction.Edit, ControllerAction.Next, ControllerAction.ExitPortalMode);
        Assert.Equal(0, CountVisible<ConfirmDialogView>(window));
        Assert.Equal((true, true, EditorPage.Figure), (Editing(window).IsOpen, Editing(window).Document.HasChanges, Editing(window).Pages.Navigation.Page));
        Assert.IsType<TouchSlider>(GetFocus(window));

        Perform(ControllerAction.ExitPortalMode, ControllerAction.MoveRight, ControllerAction.Confirm);
        await WaitUntil(() => !Editing(window).IsOpen);
        Assert.Equal(0u, Assert.IsType<SkylanderFile>(store.Read(store.GetChips(TestCatalog.Whirlwind)[0])).Experience);
    }, new DialogService());

    [AvaloniaFact]
    public Task AController_ChoosesFromDropdowns() => RunAsync(async (window, _) =>
    {
        ViewModel(window).Figures.Search.Text = "drafty";
        await StartEditingAsync(window, SkylanderGame.TrapTeam);
        var trap = Assert.IsType<TrapFile>(Editing(window).Document.Figure);
        var villains = Assert.IsType<ComboBox>(GetFocus(window));

        await OpenDropdownAsync(villains);
        Perform(ControllerAction.MoveDown, ControllerAction.MoveDown, ControllerAction.Confirm);
        Assert.False(villains.IsDropDownOpen);
        Assert.Equal((2, false), (villains.SelectedIndex, trap.ActiveVillain.IsEmpty));
        Assert.Same(villains, GetFocus(window));

        await OpenDropdownAsync(villains);
        Perform(ControllerAction.MoveDown, ControllerAction.ExitPortalMode);
        Assert.Equal((false, 2, true), (villains.IsDropDownOpen, villains.SelectedIndex, Editing(window).IsOpen));
        Assert.Same(villains, GetFocus(window));
    });

    [AvaloniaFact]
    public Task AController_UsesFieldsThatAreMadeForTyping() => RunAsync(async (window, _) =>
    {
        await StartEditingAsync(window, SkylanderGame.SpyrosAdventure);
        var editor = Assert.IsType<SkylanderEditorViewModel>(Editing(window).Document.Editor);
        editor.AdvancedMode.IsOn = true;
        ((SkylanderFile)Editing(window).Document.Figure!).Nickname = "Windy";
        Dispatcher.UIThread.RunJobs();

        var number = Focus<NumericUpDown>(window);
        Perform(ControllerAction.MoveRight, ControllerAction.MoveRight, ControllerAction.MoveLeft);
        Assert.Equal((60m, number), (number.Value, GetFocus(window)));
        Perform(ControllerAction.MoveLeft, ControllerAction.MoveLeft);
        Assert.Equal(0m, number.Value);
        Perform(ControllerAction.MoveUp);
        Assert.NotSame(number, GetFocus(window));

        var date = Focus<CalendarDatePicker>(window);
        Perform(ControllerAction.Confirm);
        Assert.True(date.IsDropDownOpen);
        Perform(ControllerAction.MoveRight, ControllerAction.Confirm);
        Assert.False(date.IsDropDownOpen);
        Assert.NotNull(date.SelectedDate);

        var nickname = window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Text == "Windy");
        nickname.Focus(NavigationMethod.Directional);
        Perform(ControllerAction.MoveRight);
        Assert.NotSame(nickname, GetFocus(window));
        Assert.True(Editing(window).IsOpen);
    });

    [AvaloniaFact]
    public Task TheOpenButton_LeadsFromTheEditorToTheGame() => RunAsync(async (window, _) =>
    {
        ShowCards(window, SkylanderGame.SpyrosAdventure);
        Perform(ControllerAction.TogglePortalMode, ControllerAction.Confirm);
        await WaitUntil(() => _portal.Content == "0:0/0");
        Perform(ControllerAction.Edit);
        await WaitUntil(() => Editing(window).IsOpen);
        Perform(ControllerAction.MoveRight);

        _dialogs.Answer = false;
        Perform(ControllerAction.TogglePortalMode);
        Assert.Equal((true, true), (Editing(window).IsOpen, _focus.HasFocus));

        _dialogs.Answer = true;
        Perform(ControllerAction.TogglePortalMode);
        await WaitUntil(() => !_focus.HasFocus);
        Assert.Equal((false, "0:0/0", null), (Editing(window).IsOpen, _portal.Content, ViewModel(window).Figures.Current.HighlightedItem));
    });

    [AvaloniaFact]
    public Task AController_TakesOverFromTheMouseWithTheOpenButton() => RunAsync(async (window, _) =>
    {
        await EditAsync(window, SkylanderGame.SpyrosAdventure, TestCatalog.Bash);
        var figure = (SkylanderFile)Editing(window).Document.Figure!;
        Perform(ControllerAction.MoveRight, ControllerAction.MoveRight);
        Assert.Equal((0u, 0), (figure.Experience, GetKeyHints(window).Count));

        Perform(ControllerAction.TogglePortalMode, ControllerAction.MoveRight);
        Assert.Equal((1000u, 5), (figure.Experience, GetKeyHints(window).Count));

        _focus.Leave();
        Perform(ControllerAction.MoveRight);
        Assert.Equal((1000u, 0), (figure.Experience, GetKeyHints(window).Count));

        await ViewModel(window).Portal.RefreshAsync();
        Perform(ControllerAction.TogglePortalMode, ControllerAction.ExitPortalMode);
        await WaitUntil(() => !Editing(window).IsOpen);
        Assert.NotNull(ViewModel(window).Figures.Current.HighlightedItem);
    });

    [AvaloniaTheory]
    [InlineData(1190)]
    [InlineData(420)]
    public Task TheRightStick_ScrollsPagesWithoutAnythingToChange(int windowWidth) => RunAsync(async (window, _) =>
    {
        (window.Width, window.Height) = (windowWidth, 500);
        await StartEditingAsync(window, SkylanderGame.SpyrosAdventure);
        Editing(window).Pages.Navigation.GoTo(EditorPage.Quests);
        Dispatcher.UIThread.RunJobs();
        var focus = GetFocus(window);

        Perform(ControllerAction.ScrollDown, ControllerAction.ScrollDown);
        var scroller = Assert.Single(window.GetVisualDescendants().OfType<FigureEditingView>().Single().GetVisualDescendants().OfType<ScrollViewer>(), scroller => scroller.Offset.Y > 0);
        Perform(ControllerAction.ScrollUp, ControllerAction.ScrollUp);

        Assert.Equal((0, focus), (scroller.Offset.Y, GetFocus(window)));
    });

    [AvaloniaFact]
    public Task AController_GoesOnAfterItsButtonWasDisabled() => RunAsync(async (window, _) =>
    {
        await StartEditingAsync(window, SkylanderGame.SpyrosAdventure);
        var start = GetFocus(window);
        Perform(ControllerAction.MoveRight);
        window.GetVisualDescendants().OfType<Button>().Single(button => button.Command == Editing(window).Document.SaveCommand).Focus(NavigationMethod.Directional);

        Perform(ControllerAction.Confirm);
        await WaitUntil(() => !Editing(window).Document.HasChanges);
        Perform(ControllerAction.MoveDown);

        Assert.Same(start, GetFocus(window));
    });

    private void Perform(params IReadOnlyList<ControllerAction> actions)
    {
        foreach (var action in actions)
        {
            _controller.Perform(action);
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>Edits the first figure of a game with a controller.</summary>
    private async Task StartEditingAsync(MainWindow window, SkylanderGame game)
    {
        ShowCards(window, game);
        Perform(ControllerAction.TogglePortalMode, ControllerAction.Edit);
        await WaitUntil(() => Editing(window).IsOpen);
    }

    /// <summary>Opens the dropdown that has the focus. Until it has its full size, a controller could get from an item to something behind the dropdown.</summary>
    private async Task OpenDropdownAsync(ComboBox dropdown)
    {
        Perform(ControllerAction.Confirm);
        Assert.True(dropdown.IsDropDownOpen);
        await WaitUntil(() => dropdown.ContainerFromIndex(dropdown.SelectedIndex)!.GetVisualAncestors().All(visual => visual.RenderTransform is null or { Value.IsIdentity: true }));
    }

    private static TControl Focus<TControl>(MainWindow window) where TControl : Control
    {
        var control = window.GetVisualDescendants().OfType<TControl>().First(control => control.IsEffectivelyVisible);
        control.Focus(NavigationMethod.Directional);
        Dispatcher.UIThread.RunJobs();
        return control;
    }

    /// <summary>Finds what the controller has selected, which has to be visible.</summary>
    private static Control GetFocus(MainWindow window)
    {
        var focus = Assert.IsType<Control>(window.FocusManager?.GetFocusedElement(), exactMatch: false);
        Assert.Contains(":focus-visible", focus.Classes);
        return focus;
    }

    private static IReadOnlyList<string> GetKeyHints(MainWindow window)
        => [.. window.GetVisualDescendants().OfType<StatusBarView>().Single(bar => bar.IsEffectivelyVisible).GetVisualDescendants().OfType<StackPanel>()
            .Where(panel => panel.IsEffectivelyVisible && panel.Classes.Contains("key-hint"))
            .Select(panel => string.Join(' ', panel.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text)))];
}
