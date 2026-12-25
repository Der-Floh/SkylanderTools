using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>A villain inside a trap - either the current one or one from the cache of earlier ones.</summary>
public sealed class TrappedVillainViewModel : ObservableObject
{
    /// <summary>The villain under edit.</summary>
    public TrappedVillain Villain { get; }

    /// <summary>Which villain it is.</summary>
    public OptionSelectorViewModel Type { get; }

    /// <summary>The hat the villain wears.</summary>
    public OptionSelectorViewModel Hat { get; }

    /// <summary>The trinket the villain wears.</summary>
    public OptionSelectorViewModel Trinket { get; }

    /// <summary>The name of the slot, or <see langword="null"/> for the current villain.</summary>
    public string? Label { get; }

    /// <summary>The slot and its villain in one line.</summary>
    public string Summary => $"{Label} — {Type.Selected?.Name}";

    /// <summary>Creates the view model.</summary>
    /// <param name="villain">The villain under edit.</param>
    /// <param name="villains">The villains to choose from.</param>
    /// <param name="hats">The hats to choose from.</param>
    /// <param name="trinkets">The trinkets to choose from.</param>
    /// <param name="label">The name of the slot, or <see langword="null"/> for the current villain.</param>
    public TrappedVillainViewModel(TrappedVillain villain, IReadOnlyList<FigureOption> villains,
        IReadOnlyList<FigureOption> hats, IReadOnlyList<FigureOption> trinkets, string? label = null)
    {
        Villain = villain;
        Label = label;
        Type = new(villains, () => villain.VillainId, id => villain.VillainId = (byte)id);
        Hat = new(hats, () => villain.Hat, id => villain.Hat = (byte)id);
        Trinket = new(trinkets, () => villain.Trinket, id => villain.Trinket = (byte)id);
        villain.PropertyChanged += OnVillainChanged;
    }

    private void OnVillainChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrappedVillain.VillainId):
                Type.Refresh();
                OnPropertyChanged(nameof(Summary));
                break;
            case nameof(TrappedVillain.Hat):
                Hat.Refresh();
                break;
            case nameof(TrappedVillain.Trinket):
                Trinket.Refresh();
                break;
        }
    }
}
