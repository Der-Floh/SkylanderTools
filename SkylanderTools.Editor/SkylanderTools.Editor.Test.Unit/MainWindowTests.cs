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
    public Task EnterInANumberField_OnlyConfirmsTheNumber() => RunAsync(async (window, viewModel) =>
    {
        _files.Files["figure.sky"] = TestFigures.CreateDump(TestFigures.Spyro);
        await viewModel.OpenAsync("figure.sky");
        Dispatcher.UIThread.RunJobs();
        var gold = GetVisible<NumericUpDown>(window).Single(field => field.FindAncestorOfType<InfoRow>()?.Label == "Gold");
        var textBox = gold.GetVisualDescendants().OfType<TextBox>().Single();

        textBox.Focus();
        textBox.SelectAll();
        window.KeyTextInput("4321");
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(4321, Assert.IsType<SkylanderFile>(viewModel.Figure).Gold);
        Assert.False(viewModel.IsAdvancedEditMode);
        Assert.True(viewModel.HasChanges);
        Assert.True(viewModel.HasFigure);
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

    private static void Click(MainWindow window, Visual visual)
    {
        var center = visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
