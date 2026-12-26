using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>The notice that a newer release is out, for copies that can't install it by themselves.</summary>
public sealed partial class UpdateNoticeViewModel(string message, Func<Task> openRelease, Action turnOffNotices)
{
    public string Message => message;

    [RelayCommand]
    private Task Open() => openRelease();

    [RelayCommand]
    private void DontShowAgain() => turnOffNotices();
}
