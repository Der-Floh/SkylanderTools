using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a Creation Crystal: money, element, nickname, battle class and appearance.</summary>
public sealed class CreationCrystalEditorViewModel : FigureEditorViewModel
{
    /// <summary>The figure under edit.</summary>
    public CreationCrystalFile Figure { get; }

    /// <summary>The battle class of the Imaginator.</summary>
    public OptionSelectorViewModel BattleClass { get; }

    /// <summary>Every value of the appearance except for the battle class.</summary>
    public IReadOnlyList<CyosFieldRowViewModel> AppearanceRows { get; }

    /// <summary>When the figure was last placed on a portal.</summary>
    public TimestampViewModel LastPlaced { get; }

    /// <summary>When the figure was last reset.</summary>
    public TimestampViewModel LastReset { get; }

    /// <summary>Creates the panel for <paramref name="figure"/>.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    public CreationCrystalEditorViewModel(CreationCrystalFile figure, IFigureCatalogService catalog) : base(figure, catalog.GetInfo(figure))
    {
        Figure = figure;
        LastPlaced = new(() => figure.LastPlaced, value => figure.LastPlaced = value);
        LastReset = new(() => figure.LastReset, value => figure.LastReset = value);

        BattleClass = new(catalog.GetBattleClasses(), () => figure.Appearance.BattleClass, id =>
        {
            figure.Appearance.BattleClass = id;
            RaiseChanged();
        });

        AppearanceRows = [.. Enumerable.Range(0, CyosAppearance.Schema.Count)
            .Where(index => CyosAppearance.Schema[index].Name != CyosAppearance.BattleClassField)
            .Select(index => new CyosFieldRowViewModel(figure.Appearance, index))];
        foreach (var row in AppearanceRows)
            row.PropertyChanged += (_, _) => RaiseChanged();
    }
}
