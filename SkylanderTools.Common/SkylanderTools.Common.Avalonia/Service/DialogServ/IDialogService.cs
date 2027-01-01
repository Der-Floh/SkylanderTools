using SkylanderTools.Common.Avalonia.ViewModels;

namespace SkylanderTools.Common.Avalonia.Service.DialogServ;

/// <summary>Asks the user something before the app goes on.</summary>
public interface IDialogService
{
    /// <summary>The question that is open right now, or <see langword="null"/>.</summary>
    ConfirmDialogViewModel? Current { get; }

    /// <summary>Asks a question that can be confirmed or cancelled. A question that is still open counts as cancelled.</summary>
    /// <param name="title">The question.</param>
    /// <param name="message">What the answer means.</param>
    /// <param name="confirmLabel">The label of the button that confirms.</param>
    /// <param name="cancelLabel">The label of the other button.</param>
    /// <returns>Whether the user confirmed.</returns>
    Task<bool> ConfirmAsync(string title, string message, string confirmLabel, string cancelLabel = "Cancel");
}
