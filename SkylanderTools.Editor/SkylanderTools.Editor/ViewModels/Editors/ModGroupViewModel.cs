using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The mods of a kind, one of which is on the vehicle.</summary>
/// <param name="title">The name of the kind.</param>
/// <param name="iconKey">The resource key of its icon.</param>
/// <param name="mods">The mods to choose from.</param>
/// <param name="selector">The choice of the mod on the vehicle.</param>
public sealed class ModGroupViewModel(string title, string iconKey, IReadOnlyList<FigureOption> mods, OptionSelectorViewModel selector)
{
    public string Title => title;

    public string IconKey => iconKey;

    public OptionSelectorViewModel Selector => selector;

    public IReadOnlyList<OptionViewModel> Mods { get; } = [.. mods.Select(mod => new OptionViewModel(mod, selector))];
}
