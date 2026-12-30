using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The search for figures by their name.</summary>
public sealed partial class FigureSearchViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    public partial string Text { get; set; } = string.Empty;

    private bool HasText => Text.Length > 0;

    [RelayCommand(CanExecute = nameof(HasText))]
    private void Clear() => Text = string.Empty;
}
