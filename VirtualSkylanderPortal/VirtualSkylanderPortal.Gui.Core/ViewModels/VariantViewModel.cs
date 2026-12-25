using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A variant in the menu of a card.</summary>
/// <param name="figure">The variant.</param>
/// <param name="choose">Runs when the user picks the variant.</param>
public sealed partial class VariantViewModel(FigureItem figure, Action<VariantViewModel> choose) : ObservableObject
{
    /// <summary>The variant.</summary>
    public FigureItem Figure => figure;

    /// <summary>The variant's tags, or "Base" for the plain figure.</summary>
    public string Label { get; } = figure.Entry is { Variants.Count: > 0 } entry ? string.Join(" ", entry.Variants) : "Base";

    /// <summary>Whether the card shows this variant.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ChooseCommand))]
    public partial bool IsShown { get; set; }

    private bool CanChoose => !IsShown;

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void Choose() => choose(this);
}
