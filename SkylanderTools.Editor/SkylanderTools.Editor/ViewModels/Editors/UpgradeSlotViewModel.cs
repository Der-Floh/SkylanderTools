using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>One upgrade of an upgrade tree.</summary>
/// <param name="upgrade">The upgrade.</param>
/// <param name="isConnected">Whether a line leads here from the upgrade beside it.</param>
/// <param name="isUnlocked">Reads whether the figure has the upgrade.</param>
/// <param name="click">Runs when the user clicks the slot, which doesn't always change the upgrade.</param>
public sealed partial class UpgradeSlotViewModel(UpgradeInfo upgrade, bool isConnected, Func<bool> isUnlocked, Action click) : ObservableObject
{
    public string Name => upgrade.Name;

    public string? Description => upgrade.Description;

    public string? Picture => upgrade.Picture;

    public bool IsConnected => isConnected;

    /// <summary>Whether the figure has the upgrade.</summary>
    public bool IsUnlocked => isUnlocked();

    /// <summary>Shows the figure's value again after it was changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(IsUnlocked));

    [RelayCommand]
    private void Click() => click();
}
