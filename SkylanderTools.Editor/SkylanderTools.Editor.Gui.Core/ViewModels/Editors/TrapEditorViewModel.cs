using System.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a trap: the currently-trapped villain plus the cache of previously-trapped
/// villains.</summary>
public sealed class TrapEditorViewModel : FigureEditorViewModel
{
    /// <summary>The strongly-typed figure under edit.</summary>
    public TrapFile Figure { get; }

    /// <summary>Creates the trap editor for <paramref name="figure"/>.</summary>
    public TrapEditorViewModel(TrapFile figure) : base(figure)
    {
        Figure = figure;

        figure.PropertyChanged += OnMutated;
        figure.ActiveVillain.PropertyChanged += OnMutated;
        foreach (var villain in figure.CachedVillains)
            villain.PropertyChanged += OnMutated;
    }

    private void OnMutated(object? sender, PropertyChangedEventArgs e) => RaiseChanged();
}
