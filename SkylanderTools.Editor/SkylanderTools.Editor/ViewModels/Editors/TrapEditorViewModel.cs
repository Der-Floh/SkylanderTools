using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a trap: the current villain and the cache of earlier ones.</summary>
public sealed partial class TrapEditorViewModel : SkyFileEditorViewModel
{
    private readonly IFigureCatalogService _catalog;
    private TrappedVillain _savedVillain;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Not used by traps, which have no values that the game counts by itself.</param>
    public TrapEditorViewModel(TrapFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        _catalog = catalog;
        Figure = figure;
        _savedVillain = figure.ActiveVillain.Clone();

        var villains = catalog.GetVillains();
        VillainCount = villains.Count(villain => villain.Id != 0);
        var hats = GetHats();
        var trinkets = catalog.GetTrinkets();

        ActiveVillain = new(figure.ActiveVillain, villains, hats, trinkets);
        CachedVillains = [.. figure.CachedVillains.Select(villain => new TrappedVillainViewModel(villain, villains, hats, trinkets))];
        SelectedCachedVillain = CachedVillains[0];
        DefaultVillain = new(villains, () => figure.VariantVillainId, id => figure.VariantVillainId = (byte)id);

        foreach (var villain in figure.CachedVillains.Prepend(figure.ActiveVillain))
            villain.PropertyChanged += (_, _) => RaiseChanged();
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The figure under edit.</summary>
    public TrapFile Figure { get; }

    /// <inheritdoc/>
    public override bool HasAdvancedMode => false;

    /// <summary>The villain that is currently trapped.</summary>
    public TrappedVillainViewModel ActiveVillain { get; }

    /// <summary>The villains that were trapped before, most recent first.</summary>
    public IReadOnlyList<TrappedVillainViewModel> CachedVillains { get; }

    /// <summary>The earlier villain that is shown for editing.</summary>
    [ObservableProperty]
    public partial TrappedVillainViewModel SelectedCachedVillain { get; set; }

    /// <summary>The villain the trap falls back to while it is empty.</summary>
    public OptionSelectorViewModel DefaultVillain { get; }

    /// <summary>How many different villains there are to catch.</summary>
    public int VillainCount { get; }

    /// <summary>Whether the trap was sold with a villain inside.</summary>
    public string PreTrappedVillain => Figure.HasPreTrappedVillain ? "Yes" : "No";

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

    /// <inheritdoc/>
    public override void RefreshPictures()
    {
        var hats = GetHats();
        foreach (var villain in CachedVillains.Prepend(ActiveVillain))
            villain.Hat.Replace(hats);
    }

    private IReadOnlyList<FigureOption> GetHats() => _catalog.GetHats(upToGame: SkylanderGame.TrapTeam);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrapFile.HasPreTrappedVillain))
            OnPropertyChanged(nameof(PreTrappedVillain));
    }

    private bool IsReplacedBy(TrappedVillain villain) => villain.VillainId != _savedVillain.VillainId;
}
