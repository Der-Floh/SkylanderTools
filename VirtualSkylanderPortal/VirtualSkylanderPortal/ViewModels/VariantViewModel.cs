using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>A variant in the menu of a card.</summary>
/// <param name="figure">The variant.</param>
/// <param name="choose">Runs when the user picks the variant.</param>
public sealed partial class VariantViewModel(FigureItem figure, Action<VariantViewModel> choose) : ObservableObject
{
    /// <summary>The variant.</summary>
    public FigureItem Figure => figure;

    /// <summary>The version of the figure, and what tells it apart from others of the same kind.</summary>
    public string Name { get; } = FigureItem.Join(" ", GetVersion(figure.Entry!), figure.Label)!;

    /// <summary>The name together with who is inside the variant, or its level.</summary>
    public string Label => FigureItem.Join(" · ", Name, figure.Content?.Name, figure.Level)!;

    /// <summary>Whether the card shows this variant.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; set; }

    [RelayCommand]
    private void Choose() => choose(this);

    // Trap Team brought the sidekicks back as minis, so that these characters have two plain figures.
    private static string GetVersion(SkyObjectEntry entry) => entry switch
    {
        { Variants.Count: > 0 } => string.Join(" ", entry.Variants),
        SkylanderEntry { SubType: SkylanderSubType.Sidekick or SkylanderSubType.Mini } sidekick => sidekick.SubType.ToString()!,
        _ => "Base",
    };
}
