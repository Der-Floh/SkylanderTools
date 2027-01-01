using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>A question that the user confirms or cancels.</summary>
public sealed partial class ConfirmDialogViewModel(string title, string message, string confirmLabel, string cancelLabel)
{
    private readonly TaskCompletionSource<bool> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public string Title => title;

    public string Message => message;

    public string ConfirmLabel => confirmLabel;

    public string CancelLabel => cancelLabel;

    /// <summary>Finishes once the user answered, with whether they confirmed.</summary>
    public Task<bool> Answer => _answer.Task;

    [RelayCommand]
    private void Confirm() => _answer.TrySetResult(true);

    [RelayCommand]
    private void Cancel() => _answer.TrySetResult(false);
}
