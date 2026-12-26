using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A choice that is shown as a tile instead of an entry in a dropdown.</summary>
public sealed class OptionViewModel : ObservableObject
{
    private readonly OptionSelectorViewModel _selector;

    /// <param name="option">The choice.</param>
    /// <param name="selector">What the choice belongs to.</param>
    public OptionViewModel(FigureOption option, OptionSelectorViewModel selector)
    {
        Option = option;
        _selector = selector;
        selector.PropertyChanged += (_, _) => OnPropertyChanged(nameof(IsSelected));
    }

    public FigureOption Option { get; }

    /// <summary>Whether the figure has this choice. It only loses it to another one.</summary>
    public bool IsSelected
    {
        get => _selector.Selected == Option;
        set
        {
            if (value)
                _selector.Selected = Option;
        }
    }
}
