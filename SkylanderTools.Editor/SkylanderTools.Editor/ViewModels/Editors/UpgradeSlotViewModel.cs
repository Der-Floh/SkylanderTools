using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>One upgrade of an upgrade tree.</summary>
/// <param name="label">The label on the slot.</param>
/// <param name="name">The full name of the upgrade.</param>
/// <param name="isFirst">Whether this is the first slot of its row.</param>
/// <param name="isUnlocked">Reads whether the figure has the upgrade.</param>
/// <param name="click">Runs when the user clicks the slot, which doesn't always change the upgrade.</param>
public sealed partial class UpgradeSlotViewModel(string label, string name, bool isFirst, Func<bool> isUnlocked, Action click) : ObservableObject
{
    public string Label => label;

    public string Name => name;

    public bool IsFirst => isFirst;

    /// <summary>Whether the figure has the upgrade.</summary>
    public bool IsUnlocked => isUnlocked();

    /// <summary>Shows the figure's value again after it was changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsUnlocked));

    [RelayCommand]
    private void Click() => click();
}
