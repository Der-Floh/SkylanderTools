using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>A variant in the menu of a card.</summary>
/// <param name="figure">The variant.</param>
/// <param name="choose">Runs when the user picks the variant.</param>
public sealed partial class VariantViewModel(FigureItem figure, Action<VariantViewModel> choose) : ObservableObject
{
    /// <summary>The variant.</summary>
    public FigureItem Figure => figure;

    /// <summary>The variant's tags, or "Base" for the plain figure.</summary>
    public string Name { get; } = figure.Entry is { Variants.Count: > 0 } entry ? string.Join(" ", entry.Variants) : "Base";

    /// <summary>The name together with the level, if the variant has one.</summary>
    public string Label => figure.Level is null ? Name : $"{Name} · {figure.Level}";

    /// <summary>Whether the card shows this variant.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; set; }

    [RelayCommand]
    private void Choose() => choose(this);
}
