using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The mods of a vehicle.</summary>
public sealed class VehicleModsViewModel : ObservableObject
{
    /// <param name="figure">The figure under edit.</param>
    /// <param name="mods">The mods that fit on the vehicle.</param>
    public VehicleModsViewModel(VehicleFile figure, VehicleModOptions mods)
        => Groups =
        [
            new("Performance", "PerformanceIcon", mods.Performance, new(mods.Performance, () => figure.PerformanceMod, mod => figure.PerformanceMod = mod)),
            new("Specialty", "SpecialtyIcon", mods.Specialty, new(mods.Specialty, () => figure.SpecialtyMod, mod => figure.SpecialtyMod = mod)),
            new("Horn", "HornIcon", mods.Horns, new(mods.Horns, () => figure.Horn, horn => figure.Horn = horn)),
        ];

    /// <summary>The kinds of mods.</summary>
    public IReadOnlyList<ModGroupViewModel> Groups { get; }

    /// <summary>The mods on the vehicle, as text.</summary>
    public string Summary => string.Join(", ", Groups.Select(group => group.Selector.Selected?.Name));

    /// <summary>Shows the figure's mods again after they changed.</summary>
    public void Refresh()
    {
        foreach (var group in Groups)
            group.Selector.Refresh();
        OnPropertyChanged(nameof(Summary));
    }
}
