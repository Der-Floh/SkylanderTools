using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a Creation Crystal: progress, nickname, battle class, appearance and play history.</summary>
public sealed class CreationCrystalEditorViewModel : SkyFileEditorViewModel
{
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    public CreationCrystalEditorViewModel(CreationCrystalFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        Figure = figure;
        Appearance = new(figure.Appearance, figure.EffectiveElement, catalog);
        Appearance.Changed += RaiseChanged;
        Element = new(catalog.GetImaginatorElements(), () => figure.Element, id =>
        {
            var previous = figure.EffectiveElement;
            figure.Element = (byte)id;
            if (figure.EffectiveElement != previous)
                Appearance.ChangeElement(figure.EffectiveElement);
        });
        BattleClass = new(catalog.GetBattleClasses(), () => figure.Appearance.BattleClass, id =>
        {
            if (catalog.FindBattleClass(id) is not { } battleClass)
                return;

            figure.Appearance.Apply(battleClass);
            Appearance.ShowBattleClass();
        });
        History = new(
            new("Last reset", () => figure.LastReset, value => figure.LastReset = value),
            new("Last placed", () => figure.LastPlaced, value => figure.LastPlaced = value),
            () => figure.CumulativeSeconds,
            value => figure.CumulativeSeconds = value,
            advancedMode);
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The figure under edit.</summary>
    public CreationCrystalFile Figure { get; }

    /// <summary>The element that is stored for 3D-printed Imaginators.</summary>
    public OptionSelectorViewModel Element { get; }

    /// <summary>The battle class of the Imaginator.</summary>
    public OptionSelectorViewModel BattleClass { get; }

    public AppearanceViewModel Appearance { get; }

    public PlayHistoryViewModel History { get; }

    /// <summary>The experience at which every level starts.</summary>
    public IReadOnlyList<double> LevelStarts { get; } = LevelProgress.GetLevelStarts(ImaginatorLevels.MaxLevel, ImaginatorLevels.GetExperience);

    /// <inheritdoc/>
    public override LevelProgress Level => LevelProgress.Create(Figure.Level, Figure.Experience, LevelStarts);

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page == EditorPage.Appearance ? Appearance : base.GetPage(page);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CreationCrystalFile.Experience))
            OnPropertyChanged(nameof(Level));
    }
}
