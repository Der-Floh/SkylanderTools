using System.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a trap: the currently-trapped villain plus the cache of previously-trapped
/// villains.</summary>
public sealed class TrapEditorViewModel : FigureEditorViewModel
{
    /// <summary>The strongly-typed figure under edit.</summary>
    public TrapFile Figure { get; }

    /// <summary>Selectable hats for the trapped villain (Trap Team and earlier), with a "No Hat" option.</summary>
    public IReadOnlyList<SkyHatEntry> Hats { get; }

    /// <summary>Selectable trinkets for the trapped villain.</summary>
    public IReadOnlyList<NamedCatalogEntry> Trinkets { get; }

    /// <summary>Selectable trappable villains, with an empty "None" option first.</summary>
    public IReadOnlyList<VillainEntry> Villains { get; }

    /// <summary>Creates the trap editor for <paramref name="figure"/>.</summary>
    public TrapEditorViewModel(TrapFile figure, ISkylanderRepository repository) : base(figure)
    {
        Figure = figure;

        var noHat = new SkyHatEntry { Id = 0, DisplayName = "No Hat" };
        Hats = [noHat, .. repository.GetAllHatEntries(SkylanderGame.TrapTeam)];
        Trinkets = repository.GetTrinkets();

        var none = new VillainEntry { Id = 0, DisplayName = "None" };
        Villains = [none, .. repository.GetVillains().OrderBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase)];

        figure.PropertyChanged += OnMutated;
        figure.ActiveVillain.PropertyChanged += OnActiveVillainChanged;
        foreach (var villain in figure.CachedVillains)
            villain.PropertyChanged += OnMutated;
    }

    /// <summary>The currently-trapped villain.</summary>
    public VillainEntry? SelectedActiveVillain
    {
        get => FindVillain(Figure.ActiveVillain.VillainId);
        set { if (value is not null) Figure.ActiveVillain.VillainId = (byte)(value.Id ?? 0); }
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

    /// <summary>The hat equipped on the currently-trapped villain.</summary>
    public SkyHatEntry? SelectedActiveVillainHat
    {
        get => FindHat(Figure.ActiveVillain.Hat);
        set { if (value is not null) Figure.ActiveVillain.Hat = (byte)(value.Id ?? 0); }
    }

    /// <summary>The trinket equipped on the currently-trapped villain.</summary>
    public NamedCatalogEntry? SelectedActiveVillainTrinket
    {
        get => FindTrinket(Figure.ActiveVillain.Trinket);
        set { if (value is not null) Figure.ActiveVillain.Trinket = (byte)value.Id; }
    }

    private SkyHatEntry? FindHat(byte id)
    {
        foreach (var hat in Hats)
        {
            if (hat.Id == id)
                return hat;
        }
        return Hats.Count > 0 ? Hats[0] : null;
    }

    private NamedCatalogEntry? FindTrinket(byte id)
    {
        foreach (var trinket in Trinkets)
        {
            if (trinket.Id == id)
                return trinket;
        }
        return null;
    }

    private void OnActiveVillainChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrappedVillain.Hat):
                OnPropertyChanged(nameof(SelectedActiveVillainHat));
                break;
            case nameof(TrappedVillain.Trinket):
                OnPropertyChanged(nameof(SelectedActiveVillainTrinket));
                break;
            case nameof(TrappedVillain.VillainId):
                OnPropertyChanged(nameof(SelectedActiveVillain));
                break;
        }
        RaiseChanged();
    }

    private void OnMutated(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TrapFile.VariantVillainId))
            OnPropertyChanged(nameof(SelectedVariantVillain));
        RaiseChanged();
    }
}
