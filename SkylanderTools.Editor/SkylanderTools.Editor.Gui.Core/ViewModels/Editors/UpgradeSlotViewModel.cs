using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>One upgrade of an upgrade tree.</summary>
/// <param name="label">The short label on the slot.</param>
/// <param name="name">The full name of the upgrade.</param>
/// <param name="isLast">Whether this is the last slot of its row.</param>
/// <param name="isUnlocked">Reads whether the figure has the upgrade.</param>
/// <param name="click">Runs when the user clicks the slot, which doesn't always change the upgrade.</param>
public sealed partial class UpgradeSlotViewModel(string label, string name, bool isLast, Func<bool> isUnlocked, Action click) : ObservableObject
{
    /// <summary>The short label on the slot.</summary>
    public string Label => label;

    /// <summary>The full name of the upgrade.</summary>
    public string Name => name;

    /// <summary>Whether this is the last slot of its row.</summary>
    public bool IsLast => isLast;

    /// <summary>Whether the figure has the upgrade.</summary>
    public bool IsUnlocked => isUnlocked();

    /// <summary>Shows the figure's value again after it was changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsUnlocked));

    [RelayCommand]
    private void Click() => click();
}
