using System.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a trap: the currently-trapped villain plus the cache of previously-trapped
/// villains, all sharing one villain form.</summary>
public sealed class TrapEditorViewModel : FigureEditorViewModel
{
    /// <summary>The strongly-typed figure under edit.</summary>
    public TrapFile Figure { get; }

    /// <summary>Selectable villains, with an empty "None" option first (shared by every villain slot and
    /// the variant-villain picker).</summary>
    public IReadOnlyList<VillainEntry> Villains { get; }

    /// <summary>The currently-trapped villain.</summary>
    public TrappedVillainViewModel ActiveVillain { get; }

    /// <summary>The cache of previously-trapped villains (most-recent first).</summary>
    public IReadOnlyList<TrappedVillainViewModel> CachedVillains { get; }

    // The active villain as of load / last save; used to detect an id change and to know which villain to
    // push into the cache on save.
    private TrappedVillain _activeBaseline;

    /// <summary>Creates the trap editor for <paramref name="figure"/>.</summary>
    public TrapEditorViewModel(TrapFile figure, ISkylanderRepository repository) : base(figure)
    {
        Figure = figure;

        var noHat = new SkyHatEntry { Id = 0, DisplayName = "No Hat" };
        IReadOnlyList<SkyHatEntry> hats = [noHat, .. repository.GetAllHatEntries(SkylanderGame.TrapTeam)];
        var trinkets = repository.GetTrinkets();

        var none = new VillainEntry { Id = 0, DisplayName = "None" };
        Villains = [none, .. repository.GetVillains().OrderBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase)];

        ActiveVillain = WrapVillain(figure.ActiveVillain, hats, trinkets);
        CachedVillains = [.. figure.CachedVillains.Select(v => WrapVillain(v, hats, trinkets))];

        _activeBaseline = figure.ActiveVillain.Clone();

        figure.PropertyChanged += OnMutated;
    }

    private TrappedVillainViewModel WrapVillain(TrappedVillain villain,
        IReadOnlyList<SkyHatEntry> hats, IReadOnlyList<NamedCatalogEntry> trinkets)
    {
        var vm = new TrappedVillainViewModel(villain, Villains, hats, trinkets);
        vm.Changed += RaiseChanged;
        return vm;
    }

    /// <summary>The trap's variant villain (loaded when the primary villain slot is empty).</summary>
    public VillainEntry? SelectedVariantVillain
    {
        get => FindVillain(Figure.VariantVillainId);
        set { if (value is not null) Figure.VariantVillainId = (byte)(value.Id ?? 0); }
    }

    private VillainEntry? FindVillain(byte id)
    {
        foreach (var villain in Villains)
        {
            if (villain.Id == id)
                return villain;
        }
        return Villains.Count > 0 ? Villains[0] : null;
    }

    /// <inheritdoc/>
    public override void PrepareForSave()
    {
        if (Figure.ActiveVillain.VillainId == _activeBaseline.VillainId)
            return;

        Figure.ApplyVillainSwap(_activeBaseline);
        _activeBaseline = Figure.ActiveVillain.Clone();
    }

    private void OnMutated(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrapFile.VariantVillainId))
            OnPropertyChanged(nameof(SelectedVariantVillain));
        RaiseChanged();
    }
}
