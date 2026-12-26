using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A hat to put on.</summary>
/// <param name="hat">The hat.</param>
/// <param name="selector">The choice of the figure's hat.</param>
public sealed class HatViewModel(FigureOption hat, OptionSelectorViewModel selector) : ObservableObject
{
    public FigureOption Hat => hat;

    /// <summary>Whether the figure wears the hat.</summary>
    public bool IsSelected
    {
        get => selector.Selected == hat;
        set
        {
            if (value)
                selector.Selected = hat;
        }
    }

    /// <summary>Shows whether the figure still wears the hat.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsSelected));
}
