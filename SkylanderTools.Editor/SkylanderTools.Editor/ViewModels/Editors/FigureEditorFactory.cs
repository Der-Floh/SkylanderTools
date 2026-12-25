using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <inheritdoc cref="IFigureEditorFactory"/>
/// <summary>Creates the factory.</summary>
/// <param name="catalog">Provides the panels with names, pictures and choices.</param>
public sealed class FigureEditorFactory(IFigureCatalogService catalog) : IFigureEditorFactory
{
    /// <inheritdoc/>
    public FigureEditorViewModel? Create(SkyFile file) => file switch
    {
        SkylanderFile skylander => new SkylanderEditorViewModel(skylander, catalog),
        VehicleFile vehicle => new VehicleEditorViewModel(vehicle, catalog),
        TrapFile trap => new TrapEditorViewModel(trap, catalog),
        CreationCrystalFile crystal => new CreationCrystalEditorViewModel(crystal, catalog),
        _ => null,
    };
}
