using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>One upgrade of an upgrade tree.</summary>
/// <param name="name">The name of the upgrade.</param>
/// <param name="isUnlocked">Reads whether the figure has the upgrade.</param>
/// <param name="click">Runs when the user clicks the slot, which doesn't always change the upgrade.</param>
public sealed partial class UpgradeSlotViewModel(string name, Func<bool> isUnlocked, Action click) : ObservableObject
{
    public string Name => name;

    /// <summary>Whether the figure has the upgrade.</summary>
    public bool IsUnlocked => isUnlocked();

    /// <summary>Shows the figure's value again after it was changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsUnlocked));

    [RelayCommand]
    private void Click() => click();
}
