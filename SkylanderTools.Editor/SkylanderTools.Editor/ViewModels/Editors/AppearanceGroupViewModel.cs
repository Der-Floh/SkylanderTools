using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Values of an Imaginator's appearance that belong together.</summary>
/// <param name="name">The name of the group.</param>
/// <param name="items">The parts and sizes.</param>
/// <param name="describe">Describes what was chosen, for the closed group.</param>
public sealed partial class AppearanceGroupViewModel(string name, IReadOnlyList<ObservableObject> items, Func<string> describe) : ObservableObject
{
    public string Name => name;

    public IReadOnlyList<ObservableObject> Items => items;

    public string Summary => describe();

    /// <summary>Whether the parts and sizes are shown.</summary>
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Shows the summary again after something was changed.</summary>
    public void RefreshSummary() => OnPropertyChanged(nameof(Summary));
}
