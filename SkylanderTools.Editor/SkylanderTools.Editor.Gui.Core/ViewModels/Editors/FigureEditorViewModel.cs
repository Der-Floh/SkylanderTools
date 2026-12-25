using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Base for the editor panels of the figure types, hosted by <see cref="MainViewModel"/>.</summary>
public abstract partial class FigureEditorViewModel : ObservableObject
{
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
    /// <param name="file">The figure under edit.</param>
    /// <param name="info">The figure's identity.</param>
    protected FigureEditorViewModel(SkyFile file, FigureInfo info)
    {
        Info = info;
        WebCode = file.WebCode;
        file.PropertyChanged += (_, _) => RaiseChanged();
    }

    /// <summary>Applies changes that only take effect with a save. Has to be repeatable, since a save can be
    /// cancelled and tried again.</summary>
    public virtual void PrepareForSave() { }

    /// <summary>Signals that the figure was changed.</summary>
    protected void RaiseChanged() => Changed?.Invoke();
}
