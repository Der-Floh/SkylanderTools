using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>The pages to switch between, some of which only exist for some types of figures.</summary>
public sealed partial class NavigationViewModel : ObservableObject
{
    private const string NoFigureTitle = "Figure";

    private readonly PageItemViewModel _figureItem = new(EditorPage.Figure, NoFigureTitle, "FigureIcon");

    public NavigationViewModel()
    {
        Items =
        [
            _figureItem,
            new(EditorPage.Hats, "Hats", "HatsIcon"),
            new(EditorPage.Mods, "Mods", "ModsIcon"),
            new(EditorPage.Challenges, "Challenges", "ChallengesIcon"),
            new(EditorPage.Quests, "Quests", "QuestsIcon"),
            new(EditorPage.Appearance, "Appearance", "AppearanceIcon"),
            new(EditorPage.Settings, "Settings", "SettingsIcon"),
        ];
        Selected = _figureItem;
        Update(info: null, editor: null);
    }

    public IReadOnlyList<PageItemViewModel> Items { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Page))]
    public partial PageItemViewModel? Selected { get; set; }

    /// <summary>The page that is shown.</summary>
    public EditorPage Page => Selected?.Page ?? EditorPage.Figure;

    public void GoTo(EditorPage page) => Selected = Items.Single(item => item.Page == page);

    /// <summary>Goes to a page before or after the one that is shown, and from the last one to the first.</summary>
    /// <param name="offset">How many pages to go on.</param>
    public void Move(int offset)
    {
        var pages = Items.Where(item => item.IsAvailable).ToList();
        Selected = pages[(pages.IndexOf(Selected ?? _figureItem) + offset + pages.Count) % pages.Count];
    }

    /// <summary>Offers the pages of a figure. A page that it doesn't have makes way for the figure's own page.</summary>
    /// <param name="info">The open figure, or <see langword="null"/> if there is none.</param>
    /// <param name="editor">Its editor, or <see langword="null"/> if there is nothing to edit.</param>
    public void Update(FigureInfo? info, FigureEditorViewModel? editor)
    {
        _figureItem.Title = info?.TypeName ?? NoFigureTitle;
        _figureItem.Symbol = info?.TypeSymbol;
        foreach (var item in Items)
            item.IsAvailable = item.Page is EditorPage.Figure or EditorPage.Settings || editor?.GetPage(item.Page) is not null;

        if (Selected is not { IsAvailable: true })
            Selected = _figureItem;
    }
}
