using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A villain inside a trap - either the current one or one from the cache of earlier ones.</summary>
public sealed class TrappedVillainViewModel : ObservableObject
{
    /// <param name="villain">The villain under edit.</param>
    /// <param name="villains">The villains to choose from.</param>
    /// <param name="hats">The hats to choose from.</param>
    /// <param name="trinkets">The trinkets to choose from.</param>
    public TrappedVillainViewModel(TrappedVillain villain, IReadOnlyList<FigureOption> villains, IReadOnlyList<FigureOption> hats, IReadOnlyList<FigureOption> trinkets)
    {
        Villain = villain;
        Type = new(villains, () => villain.VillainId, id => villain.VillainId = (byte)id);
        Hat = new(hats, () => villain.Hat, id => villain.Hat = (byte)id);
        Trinket = new(trinkets, () => villain.Trinket, id => villain.Trinket = (byte)id);
        villain.PropertyChanged += OnVillainChanged;
    }

    /// <summary>The villain under edit.</summary>
    public TrappedVillain Villain { get; }

    /// <summary>Which villain it is.</summary>
    public OptionSelectorViewModel Type { get; }

    public OptionSelectorViewModel Hat { get; }

    public OptionSelectorViewModel Trinket { get; }

    private void OnVillainChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TrappedVillain.VillainId):
                Type.Refresh();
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
