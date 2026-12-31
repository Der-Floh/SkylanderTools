using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.ViewModels;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Answers every question the way the test wants.</summary>
public sealed class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;

    public List<string> Questions { get; } = [];

    public ConfirmDialogViewModel? Current => null;

    public Task<bool> ConfirmAsync(string title, string message, string confirmLabel, string cancelLabel = "Cancel")
    {
        Questions.Add(message);
        return Task.FromResult(Answer);
    }
}
