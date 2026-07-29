using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editable wrapper around a single <see cref="TrappedVillain"/> - the active villain or a cached
/// one - exposing dropdown selections backed by the shared villain/hat/trinket catalogs. The same view model
/// (and view) is reused for every slot.</summary>
public sealed class TrappedVillainViewModel : ObservableObject
{
    private readonly TrappedVillain _villain;

    /// <summary>The underlying villain, for direct binding of its <see cref="TrappedVillain.Evolved"/> and
    /// <see cref="TrappedVillain.Nickname"/> fields.</summary>
    public TrappedVillain Villain => _villain;

    /// <summary>Selectable villains, with an empty "None" option first.</summary>
    public IReadOnlyList<VillainEntry> Villains { get; }

    /// <summary>Selectable hats, with a "No Hat" option first.</summary>
    public IReadOnlyList<SkyHatEntry> Hats { get; }

    /// <summary>Selectable trinkets.</summary>
    public IReadOnlyList<NamedCatalogEntry> Trinkets { get; }

    /// <summary>A short label for this slot (e.g. "Slot 1"), or <see langword="null"/> for the active villain.</summary>
    public string? Label { get; }

    /// <summary>A one-line summary of this slot for the cache-slot picker (label plus current villain name).</summary>
    public string SlotSummary => Label is null
        ? SelectedVillain?.DisplayName ?? "None"
        : $"{Label} — {SelectedVillain?.DisplayName ?? "None"}";

    /// <summary>Raised whenever any of the villain's fields change.</summary>
    public event Action? Changed;

    /// <summary>Wraps <paramref name="villain"/>, binding it to the shared catalog lists.</summary>
    public TrappedVillainViewModel(TrappedVillain villain, IReadOnlyList<VillainEntry> villains,
        IReadOnlyList<SkyHatEntry> hats, IReadOnlyList<NamedCatalogEntry> trinkets, string? label = null)
    {
        _villain = villain;
        Villains = villains;
        Hats = hats;
        Trinkets = trinkets;
        Label = label;
        _villain.PropertyChanged += OnVillainChanged;
    }

    /// <summary>The selected villain type.</summary>
    public VillainEntry? SelectedVillain
    {
        get => Find(Villains, v => v.Id == _villain.VillainId) ?? (Villains.Count > 0 ? Villains[0] : null);
        set { if (value is not null) _villain.VillainId = (byte)(value.Id ?? 0); }
    }

    /// <summary>The villain's equipped hat.</summary>
    public SkyHatEntry? SelectedHat
    {
        get => Find(Hats, h => h.Id == _villain.Hat) ?? (Hats.Count > 0 ? Hats[0] : null);
        set { if (value is not null) _villain.Hat = (byte)(value.Id ?? 0); }
    }

    /// <summary>The villain's equipped trinket.</summary>
    public NamedCatalogEntry? SelectedTrinket
    {
        get => Find(Trinkets, t => t.Id == _villain.Trinket);
        set { if (value is not null) _villain.Trinket = (byte)value.Id; }
    }

    private static T? Find<T>(IReadOnlyList<T> items, Func<T, bool> match) where T : class
    {
        foreach (var item in items)
        {
            if (match(item))
                return item;
        }
        return null;
    }

    private void OnVillainChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrappedVillain.VillainId):
                OnPropertyChanged(nameof(SelectedVillain));
                OnPropertyChanged(nameof(SlotSummary));
                break;
            case nameof(TrappedVillain.Hat):
                OnPropertyChanged(nameof(SelectedHat));
                break;
            case nameof(TrappedVillain.Trinket):
                OnPropertyChanged(nameof(SelectedTrinket));
                break;
        }
        Changed?.Invoke();
    }
}
