using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Selects and builds the per-type editor view model for a loaded figure.</summary>
public static class FigureEditorFactory
{
    /// <summary>Creates the matching editor for <paramref name="file"/>, or <see langword="null"/> for a
    /// figure type that carries no editable stats (e.g. a plain item).</summary>
    public static FigureEditorViewModel? Create(SkyFile file, ISkylanderRepository repository) => file switch
    {
        SkylanderFile s => new SkylanderEditorViewModel(s, repository),
        VehicleFile v => new VehicleEditorViewModel(v, repository),
        TrapFile t => new TrapEditorViewModel(t, repository),
        CreationCrystalFile c => new CreationCrystalEditorViewModel(c, repository),
        _ => null,
    };
}
