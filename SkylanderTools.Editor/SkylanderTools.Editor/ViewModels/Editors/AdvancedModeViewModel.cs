using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Whether everything can be edited, on all pages: also the values that the game normally counts by itself, and without the limits of
/// the game that a figure came out with.</summary>
public sealed partial class AdvancedModeViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LockHint))]
    [NotifyCanExecuteChangedFor(nameof(TurnOffCommand))]
    public partial bool IsOn { get; set; }

    /// <summary>What to do to change values that only this mode unlocks.</summary>
    public string LockHint => IsOn ? "You can change them now." : "Turn on Advanced mode to change them.";

    [RelayCommand(CanExecute = nameof(IsOn))]
    private void TurnOff() => IsOn = false;
}
