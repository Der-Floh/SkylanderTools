using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Base for the pages of an open figure, hosted by <see cref="MainViewModel"/>.</summary>
/// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
public abstract partial class FigureEditorViewModel(AdvancedModeViewModel advancedMode) : ObservableObject
{
    /// <summary>Raised when a link on the figure's page asks for another page.</summary>
    public event Action<EditorPage>? PageRequested;

    public AdvancedModeViewModel AdvancedMode => advancedMode;

    /// <summary>Whether this type of figure has values that only the advanced mode unlocks.</summary>
    public virtual bool HasAdvancedMode => true;

    /// <summary>The level of the figure, or <see langword="null"/> if its type has none.</summary>
    public virtual LevelProgress? Level => null;

    /// <summary>The content of a page, or <see langword="null"/> if this type of figure doesn't have the page.</summary>
    public virtual ObservableObject? GetPage(EditorPage page) => page == EditorPage.Figure ? this : null;

    /// <summary>Shows the pictures again after the user chose another design in the settings.</summary>
    public virtual void RefreshPictures() { }

    [RelayCommand]
    protected void ShowPage(EditorPage page) => PageRequested?.Invoke(page);
}
