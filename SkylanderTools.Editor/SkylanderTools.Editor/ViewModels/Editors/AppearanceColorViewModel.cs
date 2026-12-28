namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>One of the colours of an Imaginator's part.</summary>
/// <param name="name">What has this colour.</param>
/// <param name="selector">The choice of the colour.</param>
public sealed class AppearanceColorViewModel(string name, OptionSelectorViewModel selector)
{
    public string Name => name;

    public OptionSelectorViewModel Selector => selector;
}
