using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Gui.Core;
using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;
using SkylanderTools.Editor.Gui.Core.ViewModels;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;
using SkylanderTools.Editor.Gui.Core.Views;
using SkylanderTools.Editor.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Editor.Tests;

[Collection(UiCollection.Name)]
public sealed class MainWindowTests(UiSession ui)
{
    private readonly FakeFigureFileService _files = new();

    [Fact]
    public Task ShowingAFigure_DoesNotChangeIt() => RunAsync(async (window, viewModel) =>
    {
        ushort[] characterIds = [TestFigures.Spyro, TestFigures.BlastZoneTop, TestFigures.Chopscotch, TestFigures.JetStream,
            TestFigures.BitersBane, TestFigures.MagicCrystal, TestFigures.AnvilRain];
        viewModel.IsAdvancedEditMode = true;

        foreach (var characterId in characterIds)
        {
            _files.Files["figure.sky"] = TestFigures.CreateDump(characterId);
            await viewModel.OpenAsync("figure.sky");
            foreach (var expander in window.GetVisualDescendants().OfType<Expander>().ToList())
                expander.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.False(viewModel.HasChanges, $"Showing figure {characterId} changed it.");
            Assert.All(GetVisible<ComboBox>(window), box => Assert.NotNull(box.SelectedItem));
        }
    });

    [Fact]
    public Task ShowingATrapAfterAnotherOne_KeepsValuesTheCatalogDoesNotKnow() => RunAsync(async (window, viewModel) =>
    {
        var trap = TestFigures.Create<TrapFile>(TestFigures.BitersBane);
        foreach (var villain in trap.CachedVillains.Prepend(trap.ActiveVillain))
            (villain.VillainId, villain.Hat, villain.Trinket) = (200, 250, 240);
        _files.Files["other.sky"] = TestFigures.CreateDump(TestFigures.BitersBane);
        _files.Files["trap.sky"] = TestFigures.Serializer.Serialize(trap);

        await viewModel.OpenAsync("other.sky");
        Dispatcher.UIThread.RunJobs();
        await viewModel.OpenAsync("trap.sky");
        Dispatcher.UIThread.RunJobs();
        Assert.False(viewModel.HasChanges);

        var slots = GetVisible<ComboBox>(window).Single(box => box.SelectedItem is TrappedVillainViewModel);
        for (var slot = TrapFile.CachedVillainCount - 1; slot >= 0; slot--)
        {
            slots.SelectedIndex = slot;
            Dispatcher.UIThread.RunJobs();
            Assert.False(viewModel.HasChanges);
        }
    });

    [Fact]
    public Task EnterInANumberField_OnlyConfirmsTheNumber() => RunAsync(async (window, viewModel) =>
    {
        _files.Files["figure.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        await viewModel.OpenAsync("figure.sky");
        Dispatcher.UIThread.RunJobs();

        Type(window, GetGoldField(window), "4321");

        Assert.Equal(4321, Assert.IsType<SkylanderFile>(viewModel.Figure).Gold);
        Assert.False(viewModel.IsAdvancedEditMode);
        Assert.True(viewModel.HasChanges);
        Assert.True(viewModel.HasFigure);
    });

    [Fact]
    public Task AnEmptiedNumberField_ShowsItsValueAgain() => RunAsync(async (window, viewModel) =>
    {
        _files.Files["figure.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        await viewModel.OpenAsync("figure.sky");
        Dispatcher.UIThread.RunJobs();
        var gold = GetGoldField(window);
        Type(window, gold, "77");

        gold.SelectAll();
        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.True(string.IsNullOrEmpty(gold.Text));
        GetVisible<TextBox>(window).First(box => box != gold).Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("77", gold.Text);
        Assert.Equal(77, Assert.IsType<SkylanderFile>(viewModel.Figure).Gold);
        Type(window, gold, "78");
        Assert.Equal(78, Assert.IsType<SkylanderFile>(viewModel.Figure).Gold);
    });

    [Fact]
    public Task ClickOnAnotherPath_MarksOnlyBoughtUpgrades() => RunAsync(async (window, viewModel) =>
    {
        _files.Files["figure.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        await viewModel.OpenAsync("figure.sky");
        Dispatcher.UIThread.RunJobs();
        var button = GetVisible<Button>(window).Single(button => button.DataContext is UpgradeSlotViewModel { Label: "5B" });

        Click(window, button);
        Assert.DoesNotContain("unlocked", button.Classes);

        Click(window, button);
        Assert.Contains("unlocked", button.Classes);
    });

    private Task RunAsync(Func<MainWindow, MainViewModel, Task> test) => ui.RunAsync(async () =>
    {
        using var services = new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddEditorGuiCore()
            .AddSingleton<IFigureFileService>(_files)
            .AddSingleton<IPortalConnectionService, FakePortalConnectionService>()
            .AddSingleton<INotificationService, FakeNotificationService>()
            .BuildServiceProvider();

        var viewModel = services.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = viewModel, SizeToContent = SizeToContent.Manual, Width = 1080, Height = 900 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await test(window, viewModel);
        window.Close();
    });

    private static IEnumerable<T> GetVisible<T>(Visual root) where T : Visual
        => root.GetVisualDescendants().OfType<T>().Where(visual => visual.IsEffectivelyVisible);

    private static TextBox GetGoldField(MainWindow window)
        => GetVisible<NumericUpDown>(window)
            .Single(field => field.FindAncestorOfType<InfoRow>()?.Label == "Gold")
            .GetVisualDescendants().OfType<TextBox>().Single();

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
