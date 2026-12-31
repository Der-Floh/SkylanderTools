using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Avalonia.Views;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Views;

public sealed class AppContainerTests : IDisposable
{
    private readonly ServiceProvider _services = TestServices.Create();

    public void Dispose() => _services.Dispose();

    [AvaloniaFact]
    public void Scale_AppliesToEverythingInside()
    {
        var content = new Border();
        var window = Show(content);
        Assert.Equal(1000, content.Bounds.Width);

        _services.GetRequiredService<IAppearanceService>().Apply(new AppearanceSettings { ScalePercent = 125 });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(800, content.Bounds.Width);
        window.Close();
    }

    [AvaloniaFact]
    public void MouseWheel_ScrollsThePageAcrossItsFields()
    {
        Control[] fields =
        [
            new ComboBox { ItemsSource = new[] { "One", "Two", "Three" }, SelectedIndex = 1 },
            new CalendarDatePicker { SelectedDate = new DateTime(2011, 11, 13) },
            new NumericUpDown { Value = 5 },
        ];
        var page = new StackPanel();
        page.Children.AddRange(fields);
        page.Children.Add(new Border { Height = 5000 });
        var scroller = new ScrollViewer { Content = page };
        var window = Show(scroller);

        foreach (var field in fields)
        {
            scroller.Offset = default;
            (field.Focusable ? field : field.GetVisualDescendants().OfType<TextBox>().Single()).Focus();
            Dispatcher.UIThread.RunJobs();
            window.MouseWheel(field.TranslatePoint(new Point(field.Bounds.Width / 2, field.Bounds.Height / 2), window)!.Value, new Vector(0, -1));

            Assert.True(scroller.Offset.Y > 0, $"The page doesn't scroll across a {field.GetType().Name}.");
        }

        Assert.Equal(1, ((ComboBox)fields[0]).SelectedIndex);
        Assert.Equal(new DateTime(2011, 11, 13), ((CalendarDatePicker)fields[1]).SelectedDate);
        Assert.Equal(5, ((NumericUpDown)fields[2]).Value);
        window.Close();
    }

    [AvaloniaFact]
    public void MouseWheel_StillScrollsAnOpenDropdown()
    {
        var box = new ComboBox { ItemsSource = Enumerable.Range(1, 200).ToList(), SelectedIndex = 0, MaxDropDownHeight = 200 };
        var window = Show(box);
        box.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        var list = box.GetLogicalDescendants().OfType<ComboBoxItem>().First().FindAncestorOfType<ScrollViewer>()!;
        var root = TopLevel.GetTopLevel(list)!;

        root.MouseWheel(list.TranslatePoint(new Point(20, 50), root)!.Value, new Vector(0, -3));

        Assert.True(list.Offset.Y > 0);
        Assert.Equal(0, box.SelectedIndex);
        window.Close();
    }

    [AvaloniaFact]
    public void Messages_FromBeforeTheStart_AreShown()
    {
        _services.GetRequiredService<INotificationService>().ShowWarning("No controller found.");

        var window = Show(new Border());

        Assert.Contains("No controller found.", GetTexts(window));
        window.Close();
    }

    [AvaloniaFact]
    public void Messages_UseTheFontOfTheApp()
    {
        _services.GetRequiredService<INotificationService>().ShowSuccess("The figure is saved.");

        var window = Show(new Border());

        var message = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == "The figure is saved.");
        Assert.Equal(window.FindResource("AppFontFamily"), message.FontFamily);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("Restart now", true)]
    [InlineData("Later", false)]
    public async Task Notice_ShowsItsButtonsAndClosesWithThem(string label, bool restarts)
    {
        var window = Show(new Border());
        var isRestarted = false;

        _services.GetRequiredService<INotificationService>().ShowNotice(
            new NoticeViewModel("Update ready", "Test App 1.1.0 installs later.", new("Restart now", new RelayCommand(() => isRestarted = true), IsMain: true), NoticeAction.Close("Later")), NotificationType.Success);
        Dispatcher.UIThread.RunJobs();
        var card = window.GetVisualDescendants().OfType<NotificationCard>().Single();
        await AnimateUntilAsync(() => card.Opacity == 1);
        var button = card.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, label));
        Assert.True(button.IsEffectivelyEnabled);
        Click(window, button);

        Assert.Equal(restarts, isRestarted);
        Assert.True(card.IsClosing);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Notice_TellsThatTheUserHasClosedIt(bool withItsOwnButton)
    {
        var window = Show(new Border());
        var isClosed = false;
        _services.GetRequiredService<INotificationService>().ShowNotice(
            new NoticeViewModel("RPCS3 connected", "One more step.", NoticeAction.Close("Got it")), NotificationType.Information, () => isClosed = true);
        Dispatcher.UIThread.RunJobs();
        var card = window.GetVisualDescendants().OfType<NotificationCard>().Single();
        await AnimateUntilAsync(() => card.Opacity == 1);
        Assert.False(isClosed);

        Click(window, card.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Got it") == withItsOwnButton));
        await AnimateUntilAsync(() => isClosed);

        Assert.True(isClosed);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("Discard", true)]
    [InlineData("Keep them", false)]
    public async Task Dialog_CoversTheAppUntilItIsAnswered(string answer, bool expected)
    {
        var below = new Button { Content = "Below", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left };
        var window = Show(below);

        var result = _services.GetRequiredService<IDialogService>().ConfirmAsync("Discard your changes?", "They aren't saved yet.", "Discard", "Keep them");
        window.MouseMove(default);
        Assert.NotSame(below, GetHit(window, below));
        Click(window, window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, answer)));

        Assert.Equal(expected, await result);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(window.GetVisualDescendants().OfType<ConfirmDialogView>());
        window.Close();
    }

    [AvaloniaFact]
    public async Task Dialog_KeepsTheFocusUntilItIsAnswered()
    {
        var (first, second) = (new Button { Content = "First" }, new Button { Content = "Second" });
        var window = Show(new StackPanel { Children = { first, second } });
        second.Focus(NavigationMethod.Tab);

        var result = _services.GetRequiredService<IDialogService>().ConfirmAsync("Discard your changes?", "They aren't saved yet.", "Discard");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(("Cancel", true), GetFocus(window));
        Assert.Equal(["Discard", "Cancel", "Discard", "Cancel"], new[] { PhysicalKey.ArrowRight, PhysicalKey.ArrowDown, PhysicalKey.ArrowLeft, PhysicalKey.ArrowUp }.Select(key =>
        {
            window.KeyPressQwerty(key, RawInputModifiers.None);
            return GetFocus(window).Content;
        }));

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.False(await result);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(("Second", true), GetFocus(window));
        window.Close();

        static (object? Content, bool IsVisible) GetFocus(Window window)
        {
            var button = (Button)window.FocusManager!.GetFocusedElement()!;
            return (button.Content, button.Classes.Contains(":focus-visible"));
        }
    }

    [AvaloniaFact]
    public async Task Dialog_IsCancelledByAnotherOne()
    {
        var dialogs = _services.GetRequiredService<IDialogService>();
        var first = dialogs.ConfirmAsync("First?", string.Empty, "Yes");
        var second = dialogs.ConfirmAsync("Second?", string.Empty, "Yes");

        Assert.False(await first);
        Assert.Equal("Second?", dialogs.Current?.Title);
        dialogs.Current?.ConfirmCommand.Execute(null);
        Assert.True(await second);
        Assert.Null(dialogs.Current);
    }

    [AvaloniaFact]
    public void Settings_ApplyAndStoreEveryChoice()
    {
        var view = new SettingsView { DataContext = _services.GetRequiredService<SettingsViewModel>() };
        var window = Show(view);
        var settings = _services.GetRequiredService<ISettingsService>();

        Click(window, view.GetVisualDescendants().OfType<ListBoxItem>().Single(item => item.DataContext is Data.Choice<AppTheme> { Value: AppTheme.Dark }));
        Click(window, view.GetVisualDescendants().OfType<ListBoxItem>().Single(item => item.DataContext is Data.Choice<UiDensity> { Value: UiDensity.Roomy }));
        Click(window, view.GetVisualDescendants().OfType<SettingSwitch>().First());

        Assert.Equal((AppTheme.Dark, UiDensity.Roomy, false), (settings.Current.Appearance.Theme, settings.Current.Appearance.Density, settings.Current.Window.RememberPlacement));
        Assert.Equal(global::Avalonia.Styling.ThemeVariant.Dark, Application.Current!.ActualThemeVariant);
        _services.GetRequiredService<IAppearanceService>().Apply(new AppearanceSettings());
        window.Close();
    }

    private Window Show(Control content)
    {
        var window = new Window { Width = 1000, Height = 800, Content = ActivatorUtilities.CreateInstance<AppContainer>(_services, content) };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static async Task AnimateUntilAsync(Func<bool> condition)
    {
        var ticks = 0;
        do
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
        while (!condition() && ++ticks < 100);
    }

    private static IEnumerable<string?> GetTexts(Window window) => window.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text);

    private static object? GetHit(Window window, Visual visual)
        => (window.InputHitTest(GetCenter(window, visual)) as Visual)?.GetSelfAndVisualAncestors().OfType<Button>().FirstOrDefault();

    private static void Click(Window window, Visual visual)
    {
        var center = GetCenter(window, visual);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static Point GetCenter(Window window, Visual visual) => visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;
}
