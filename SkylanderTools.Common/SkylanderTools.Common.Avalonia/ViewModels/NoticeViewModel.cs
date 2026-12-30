using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>A notice that stays until one of its buttons closes it.</summary>
/// <param name="Title">What the notice is about.</param>
/// <param name="Message">What there is to say.</param>
/// <param name="Actions">Its buttons.</param>
public sealed record NoticeViewModel(string Title, string Message, params IReadOnlyList<NoticeAction> Actions);

/// <summary>A button of a notice, which also closes it.</summary>
/// <param name="Label">The text on the button.</param>
/// <param name="Command">What it does besides that.</param>
/// <param name="IsMain">Whether it stands out from the others.</param>
public sealed record NoticeAction(string Label, ICommand Command, bool IsMain = false)
{
    /// <summary>Creates a button that only closes the notice.</summary>
    // Avalonia keeps a button disabled whose bound command is null.
    public static NoticeAction Close(string label) => new(label, new RelayCommand(() => { }));
}
