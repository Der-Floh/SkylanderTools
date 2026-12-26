using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Values of an Imaginator's appearance that belong together.</summary>
/// <param name="name">The name of the group.</param>
/// <param name="values">The values.</param>
/// <param name="isOpen">Whether the values are shown right away.</param>
public sealed partial class AppearanceGroupViewModel(string name, IReadOnlyList<AppearanceValueViewModel> values, bool isOpen) : ObservableObject
{
    public string Name { get; } = name;

    public IReadOnlyList<AppearanceValueViewModel> Values { get; } = values;

    public string Summary { get; } = $"{values.Count} values";

    [ObservableProperty]
    public partial bool IsOpen { get; set; } = isOpen;
}
