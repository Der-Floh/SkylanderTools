using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Base for the editors of the figure types, hosted by <see cref="MainViewModel"/>.</summary>
public abstract partial class FigureEditorViewModel : ObservableObject
{
    private readonly SkyFile _figure;

    /// <summary>Raised whenever the figure was changed.</summary>
    public event Action? Changed;

    /// <summary>Raised when a link on the figure's page asks for another page.</summary>
    public event Action<EditorPage>? PageRequested;

    /// <param name="figure">The figure under edit.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    protected FigureEditorViewModel(SkyFile figure, AdvancedModeViewModel advancedMode)
    {
        _figure = figure;
        AdvancedMode = advancedMode;
        figure.PropertyChanged += (_, _) => RaiseChanged();
    }

    public AdvancedModeViewModel AdvancedMode { get; }

    /// <summary>Whether this type of figure has values that only the advanced mode unlocks.</summary>
    public virtual bool HasAdvancedMode => true;

    /// <summary>The level of the figure, or <see langword="null"/> if its type has none.</summary>
    public virtual LevelProgress? Level => null;

    /// <summary>The content of a page, or <see langword="null"/> if this type of figure doesn't have the page.</summary>
    public virtual ObservableObject? GetPage(EditorPage page) => page == EditorPage.Figure ? this : null;

    /// <summary>Creates the copy of the figure to save, with changes that only take effect with a save.</summary>
    public virtual SkyFile CreateSnapshot() => _figure.Clone();

    /// <summary>Applies the changes that only take effect with a save, now that it succeeded.</summary>
    /// <param name="snapshot">The copy that was saved.</param>
    public virtual void HandleSaved(SkyFile snapshot) { }

    /// <summary>Shows the pictures again after the user chose another design in the settings.</summary>
    public virtual void RefreshPictures() { }

    /// <summary>Signals that the figure was changed.</summary>
    protected void RaiseChanged() => Changed?.Invoke();

    [RelayCommand]
    private void ShowPage(EditorPage page) => PageRequested?.Invoke(page);
}
