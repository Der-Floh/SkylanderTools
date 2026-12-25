using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a trap: the current villain and the cache of earlier ones.</summary>
public sealed partial class TrapEditorViewModel : FigureEditorViewModel
{
    private TrappedVillain _savedVillain;

    /// <summary>The figure under edit.</summary>
    public TrapFile Figure { get; }

    /// <summary>The villain that is currently trapped.</summary>
    public TrappedVillainViewModel ActiveVillain { get; }

    /// <summary>The villains that were trapped before, most recent first.</summary>
    public IReadOnlyList<TrappedVillainViewModel> CachedVillains { get; }

    /// <summary>The earlier villain that is shown for editing.</summary>
    [ObservableProperty]
    public partial TrappedVillainViewModel SelectedCachedVillain { get; set; }

    /// <summary>The villain the trap falls back to while it is empty.</summary>
    public OptionSelectorViewModel DefaultVillain { get; }

    /// <summary>Creates the panel for <paramref name="figure"/>.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    public TrapEditorViewModel(TrapFile figure, IFigureCatalogService catalog) : base(figure, catalog.GetInfo(figure))
    {
        Figure = figure;
        _savedVillain = figure.ActiveVillain.Clone();

        var villains = catalog.GetVillains();
        var hats = catalog.GetHats(upToGame: SkylanderGame.TrapTeam);
        var trinkets = catalog.GetTrinkets();

        ActiveVillain = new(figure.ActiveVillain, villains, hats, trinkets);
        CachedVillains = [.. figure.CachedVillains.Select((villain, index) => new TrappedVillainViewModel(villain, villains, hats, trinkets, $"Slot {index + 1}"))];
        SelectedCachedVillain = CachedVillains[0];
        DefaultVillain = new(villains, () => figure.VariantVillainId, id => figure.VariantVillainId = (byte)id);

        foreach (var villain in figure.CachedVillains.Prepend(figure.ActiveVillain))
            villain.PropertyChanged += (_, _) => RaiseChanged();
    }

    /// <inheritdoc/>
    /// <remarks>A villain that was replaced moves into the cache, like in the game.</remarks>
    public override SkyFile CreateSnapshot()
    {
        var snapshot = (TrapFile)Figure.Clone();
        if (IsReplacedBy(snapshot.ActiveVillain))
            snapshot.ApplyVillainSwap(_savedVillain);
        return snapshot;
    }

    /// <inheritdoc/>
    public override void HandleSaved(SkyFile snapshot)
    {
        var villain = ((TrapFile)snapshot).ActiveVillain;
        if (IsReplacedBy(villain))
            Figure.ApplyVillainSwap(_savedVillain);
        _savedVillain = villain.Clone();
    }

    private bool IsReplacedBy(TrappedVillain villain) => villain.VillainId != _savedVillain.VillainId;
}
