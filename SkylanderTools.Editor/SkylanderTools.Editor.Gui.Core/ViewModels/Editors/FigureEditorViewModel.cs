using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

using SkylanderTools.Editor.Gui.Core.Display;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Base for the per-figure-type editor panels hosted by <see cref="MainViewModel"/>. Each concrete
/// editor owns the type-specific stat editing for one <see cref="SkyFile"/> subclass; the host selects the
/// matching view via a DataTemplate and listens to <see cref="Changed"/> to refresh its save/dirty state.</summary>
public abstract partial class FigureEditorViewModel : ObservableObject
{
    /// <summary>The figure being edited.</summary>
    public SkyFile File { get; }

    /// <summary>Identity info (name, element, series, variant) shared by every figure type.</summary>
    public FigureDisplayInfo Info { get; }

    /// <summary>The figure's web code, derived from its identity bytes.</summary>
    public string WebCode => File.WebCode;

    /// <summary>Whether the host's advanced-edit toggle is on (drives inline editors that are read-only otherwise).</summary>
    [ObservableProperty]
    public partial bool IsAdvancedEditMode { get; set; }

    /// <summary>Raised whenever the editor mutates the figure, so the host can re-evaluate unsaved changes.</summary>
    public event Action? Changed;

    /// <summary>Initializes the base with the figure under edit.</summary>
    protected FigureEditorViewModel(SkyFile file)
    {
        File = file;
        Info = FigureDisplayResolver.Resolve(file.Entry, file);
    }

    /// <summary>Signals that the figure was mutated.</summary>
    protected void RaiseChanged() => Changed?.Invoke();

    /// <summary>Applies any deferred, save-time transforms to the figure just before it is serialized.
    /// The default does nothing; overrides must be idempotent (a save may be retried).</summary>
    public virtual void PrepareForSave() { }
}
