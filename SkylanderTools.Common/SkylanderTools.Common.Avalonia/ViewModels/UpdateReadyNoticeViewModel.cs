using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>The notice that a newer release is downloaded and gets installed when the app closes.</summary>
public sealed partial class UpdateReadyNoticeViewModel(string message, Action restart)
{
    public string Message => message;

    [RelayCommand]
    private void Restart() => restart();
}
