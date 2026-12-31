using Avalonia.Headless.XUnit;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;
using SkylanderTools.Editor.ViewModels.Pages;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly FakeFigureFileService _files = new();
    private readonly ServiceProvider _services;
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _services = TestServices.Create(_files);
        _viewModel = _services.GetRequiredService<MainViewModel>();
    }

    public void Dispose() => _services.Dispose();

    [AvaloniaFact]
    public async Task Pages_DependOnTheTypeOfTheFigure()
    {
        Assert.IsType<StartPageViewModel>(_viewModel.Pages.CurrentPage);
        Assert.Equal([EditorPage.Figure, EditorPage.Settings], GetPages());

        await OpenAsync(TestFigures.Spyro);
        Assert.IsType<SkylanderEditorViewModel>(_viewModel.Pages.CurrentPage);
        Assert.Equal([EditorPage.Figure, EditorPage.Hats, EditorPage.Challenges, EditorPage.Quests, EditorPage.Settings], GetPages());

        await OpenAsync(TestFigures.Chopscotch);
        Assert.Equal([EditorPage.Figure, EditorPage.Hats, EditorPage.Challenges, EditorPage.Settings], GetPages());

        await OpenAsync(TestFigures.JetStream);
        Assert.IsType<VehicleEditorViewModel>(_viewModel.Pages.CurrentPage);
        Assert.Equal([EditorPage.Figure, EditorPage.Mods, EditorPage.Settings], GetPages());

        await OpenAsync(TestFigures.MagicCrystal);
        Assert.IsType<CreationCrystalEditorViewModel>(_viewModel.Pages.CurrentPage);
        Assert.Equal([EditorPage.Figure, EditorPage.Appearance, EditorPage.Settings], GetPages());

        await OpenAsync(TestFigures.AnvilRain);
        Assert.IsType<ReadOnlyFigurePageViewModel>(_viewModel.Pages.CurrentPage);
        Assert.Equal([EditorPage.Figure, EditorPage.Settings], GetPages());
        Assert.Equal("Item", _viewModel.Pages.Navigation.Items[0].Title);
    }

    [AvaloniaFact]
    public async Task OpeningAFigure_ShowsItsPage()
    {
        _viewModel.Pages.Navigation.GoTo(EditorPage.Settings);
        Assert.Same(_viewModel.Pages.Settings, _viewModel.Pages.CurrentPage);

        await OpenAsync(TestFigures.Spyro);

        Assert.Equal(EditorPage.Figure, _viewModel.Pages.Navigation.Page);
        Assert.True(_viewModel.Pages.IsFigurePanelVisible);
        Assert.Equal("SkylanderTools Editor - Spyro", _viewModel.Title);
    }

    [AvaloniaFact]
    public async Task Moving_GoesAroundThePagesThatTheFigureHas()
    {
        await OpenAsync(TestFigures.Spyro);

        Assert.Equal([EditorPage.Hats, EditorPage.Challenges, EditorPage.Quests, EditorPage.Settings, EditorPage.Figure], Enumerable.Range(0, 5).Select(_ => Move(1)));
        Assert.Equal([EditorPage.Settings, EditorPage.Quests], Enumerable.Range(0, 2).Select(_ => Move(-1)));

        EditorPage Move(int offset)
        {
            _viewModel.Pages.Navigation.Move(offset);
            return _viewModel.Pages.Navigation.Page;
        }
    }

    [AvaloniaFact]
    public async Task Reset_StaysOnThePage()
    {
        await OpenAsync(TestFigures.Spyro);
        var editor = Assert.IsType<SkylanderEditorViewModel>(_viewModel.Document.Editor);
        editor.ShowPageCommand.Execute(EditorPage.Quests);
        Assert.Same(editor.Quests, _viewModel.Pages.CurrentPage);
        editor.Quests.Groups[0].Quests[0].Value = 5;

        _viewModel.Document.ResetCommand.Execute(null);

        Assert.Equal(EditorPage.Quests, _viewModel.Pages.Navigation.Page);
        Assert.Equal(0, Assert.IsType<QuestsViewModel>(_viewModel.Pages.CurrentPage).Groups[0].Quests[0].Value);
    }

    [AvaloniaFact]
    public void PortalMode_WaitsForAFigure()
    {
        _viewModel.Pages.Navigation.GoTo(EditorPage.Settings);

        _viewModel.Document.IsPortalMode = true;

        Assert.IsType<WaitingPageViewModel>(_viewModel.Pages.CurrentPage);
        Assert.False(_viewModel.Pages.IsFigurePanelVisible);
    }

    [AvaloniaFact]
    public async Task OpenFigure_GivesTheAppItsElement()
    {
        var appearance = Assert.IsType<FakeAppearanceService>(_services.GetRequiredService<IAppearanceService>());

        await OpenAsync(TestFigures.Spyro);

        Assert.Equal(SkylanderElement.Magic, appearance.Element);
    }

    [AvaloniaFact]
    public async Task AnotherHatDesign_ReachesTheOpenFigure()
    {
        await OpenAsync(TestFigures.Spyro);
        var editor = Assert.IsType<SkylanderEditorViewModel>(_viewModel.Document.Editor);
        Assert.Equal("Hat/0.webp", editor.Hat.Selected?.Picture);

        _viewModel.Pages.Settings.SelectedHatDesign = _viewModel.Pages.Settings.HatDesigns.Single(design => design.Value == HatDesign.Original);

        Assert.Equal("Hat/Original/0.webp", editor.Hat.Selected?.Picture);
        Assert.Same(editor, _viewModel.Document.Editor);
        Assert.False(_viewModel.Document.HasChanges);
    }

    private Task OpenAsync(ushort characterId)
    {
        _files.Files["figure.sky"] = TestFigures.CreateDump(characterId);
        return _viewModel.Document.OpenAsync("figure.sky");
    }

    private IEnumerable<EditorPage> GetPages() => _viewModel.Pages.Navigation.Items.Where(item => item.IsAvailable).Select(item => item.Page);
}
