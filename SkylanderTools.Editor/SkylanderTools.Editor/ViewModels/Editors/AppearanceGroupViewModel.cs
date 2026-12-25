using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Values of an Imaginator's appearance that belong together.</summary>
/// <param name="name">The name of the group.</param>
/// <param name="values">The values.</param>
/// <param name="hasSliders">Whether the values are sizes, which sliders show best.</param>
public sealed partial class AppearanceGroupViewModel(string name, IReadOnlyList<AppearanceValueViewModel> values, bool hasSliders) : ObservableObject
{
    public string Name { get; } = name;

    public IReadOnlyList<AppearanceValueViewModel> Values { get; } = values;

    public string Summary { get; } = $"{values.Count} values";

    public bool HasSliders { get; } = hasSliders;

    [ObservableProperty]
    public partial bool IsOpen { get; set; } = hasSliders;
}
