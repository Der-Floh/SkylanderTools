using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Base for the editor panels of the figure types, hosted by <see cref="MainViewModel"/>.</summary>
public abstract partial class FigureEditorViewModel : ObservableObject
{
    private readonly SkyFile _figure;

    /// <summary>The identity that every kind of figure has.</summary>
    public FigureInfo Info { get; }

    /// <summary>The figure's web code.</summary>
    public string WebCode { get; }

    /// <summary>Whether values that are normally read-only can be edited.</summary>
    [ObservableProperty]
    public partial bool IsAdvancedEditMode { get; set; }

    /// <summary>Raised whenever the figure was changed.</summary>
    public event Action? Changed;

    /// <summary>Creates the panel for a figure.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="info">The figure's identity.</param>
    protected FigureEditorViewModel(SkyFile figure, FigureInfo info)
    {
        _figure = figure;
        Info = info;
        WebCode = figure.WebCode;
        figure.PropertyChanged += (_, _) => RaiseChanged();
    }

    /// <summary>Creates the copy of the figure to save, with changes that only take effect with a save.</summary>
    public virtual SkyFile CreateSnapshot() => _figure.Clone();

    /// <summary>Applies the changes that only take effect with a save, now that it succeeded.</summary>
    /// <param name="snapshot">The copy that was saved.</param>
    public virtual void HandleSaved(SkyFile snapshot) { }

    /// <summary>Signals that the figure was changed.</summary>
    protected void RaiseChanged() => Changed?.Invoke();
}
