using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.ViewModels;

namespace SkylanderTools.Common.Avalonia.Service.DialogServ;

/// <inheritdoc cref="IDialogService"/>
public sealed partial class DialogService : ObservableObject, IDialogService
{
    [ObservableProperty]
    public partial ConfirmDialogViewModel? Current { get; private set; }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmLabel, string cancelLabel = "Cancel")
    {
        Current?.CancelCommand.Execute(null);

        var dialog = new ConfirmDialogViewModel(title, message, confirmLabel, cancelLabel);
        Current = dialog;
        var isConfirmed = await dialog.Answer;
        if (Current == dialog)
            Current = null;
        return isConfirmed;
    }
}
