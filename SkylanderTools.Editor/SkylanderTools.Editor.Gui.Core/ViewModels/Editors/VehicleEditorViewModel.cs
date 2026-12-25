using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a SuperChargers vehicle: experience, gearbits, upgrades, mods and looks.</summary>
public sealed class VehicleEditorViewModel : FigureEditorViewModel
{
    /// <summary>The figure under edit.</summary>
    public VehicleFile Figure { get; }

    /// <summary>The vehicle's decoration.</summary>
    public OptionSelectorViewModel Decoration { get; }

    /// <summary>The vehicle's topper.</summary>
    public OptionSelectorViewModel Topper { get; }

    /// <summary>The vehicle's neon.</summary>
    public OptionSelectorViewModel Neon { get; }

    /// <summary>The vehicle's shout.</summary>
    public OptionSelectorViewModel Shout { get; }

    /// <summary>When the vehicle was last placed on a portal.</summary>
    public TimestampViewModel LastPlaced { get; }

    /// <summary>When the vehicle was last reset.</summary>
    public TimestampViewModel LastReset { get; }

    /// <summary>Creates the panel for <paramref name="figure"/>.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    public VehicleEditorViewModel(VehicleFile figure, IFigureCatalogService catalog) : base(figure, catalog.GetInfo(figure))
    {
        Figure = figure;

        var options = catalog.GetVehicleOptions();
        Decoration = new(options.Decorations, () => figure.Decoration, id => figure.Decoration = (byte)id);
        Topper = new(options.Toppers, () => figure.Topper, id => figure.Topper = (byte)id);
        Neon = new(options.Neons, () => figure.Neon, id => figure.Neon = (byte)id);
        Shout = new(options.Shouts, () => figure.Shout, id => figure.Shout = (byte)id);

        LastPlaced = new(() => figure.LastPlaced, value => figure.LastPlaced = value);
        LastReset = new(() => figure.LastReset, value => figure.LastReset = value);
    }
}
