using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <inheritdoc cref="IFigureEditorFactory"/>
/// <summary>Creates the factory.</summary>
/// <param name="catalog">Provides the editors with names, pictures and choices.</param>
/// <param name="advancedMode">Tells the editors whether the values the game counts by itself can be edited.</param>
public sealed class FigureEditorFactory(IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : IFigureEditorFactory
{
    /// <inheritdoc/>
    public SkyFileEditorViewModel? Create(SkyFile file) => file switch
    {
        SkylanderFile skylander => new SkylanderEditorViewModel(skylander, catalog, advancedMode),
        VehicleFile vehicle => new VehicleEditorViewModel(vehicle, catalog, advancedMode),
        TrapFile trap => new TrapEditorViewModel(trap, catalog, advancedMode),
        CreationCrystalFile crystal => new CreationCrystalEditorViewModel(crystal, catalog, advancedMode),
        _ => null,
    };
}
