using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Base for the editors of the figure types, each of which changes the content of one chip.</summary>
public abstract class SkyFileEditorViewModel : FigureEditorViewModel
{
    private readonly SkyFile _figure;

    /// <summary>Raised whenever the figure was changed.</summary>
    public event Action? Changed;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    protected SkyFileEditorViewModel(SkyFile figure, AdvancedModeViewModel advancedMode) : base(advancedMode)
    {
        _figure = figure;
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
