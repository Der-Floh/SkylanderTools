using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>A part, power or sound of an Imaginator.</summary>
/// <param name="name">The name of the part.</param>
/// <param name="selector">The choice of the part.</param>
/// <param name="colors">The colours of the part.</param>
/// <param name="hasPictures">Whether the choices have pictures.</param>
public sealed class AppearancePartViewModel(string name, OptionSelectorViewModel selector, IReadOnlyList<AppearanceColorViewModel> colors, bool hasPictures) : ObservableObject
{
    public string Name => name;

    public OptionSelectorViewModel Selector => selector;

    public IReadOnlyList<AppearanceColorViewModel> Colors => colors;

    public bool HasPictures => hasPictures;

    /// <summary>The name of the chosen part.</summary>
    public string? Choice => selector.Selected?.Name;
}
