using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>The card of a character, showing one of its variants.</summary>
public sealed partial class SkylanderItemViewModel : ObservableObject, IFigureSource
{
    private readonly Func<SkyObjectEntry, Task> _addToPortal;
    private VariantViewModel _chosenVariant;

    /// <summary>The variants to choose from.</summary>
    public IReadOnlyList<VariantViewModel> Variants { get; }

    /// <summary>Whether there is more than one variant.</summary>
    public bool HasVariants => Variants.Count > 1;

    /// <summary>The figure that the card shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Entry))]
    public partial FigureItem Figure { get; private set; }

    /// <summary>The catalog entry of the figure that the card shows.</summary>
    public SkyObjectEntry Entry => Figure.Entry!;

    /// <summary>Whether the card is selected with a controller.</summary>
    [ObservableProperty]
    public partial bool IsHighlighted { get; set; }

    /// <summary>Creates the card.</summary>
    /// <param name="group">The character with its variants.</param>
    /// <param name="addToPortal">Places a figure on the portal.</param>
    public SkylanderItemViewModel(FigureGroup group, Func<SkyObjectEntry, Task> addToPortal)
    {
        _addToPortal = addToPortal;
        Variants = [.. group.Variants.Select(variant => new VariantViewModel(variant, Choose))];
        _chosenVariant = Variants.Single(variant => variant.Figure == group.DefaultVariant);
        Figure = group.DefaultVariant;
        Show(_chosenVariant);
    }

    /// <summary>Chooses the variant after the shown one, or the first after the last.</summary>
    public void ChooseNextVariant()
        => Choose(Variants.SkipWhile(variant => !variant.IsShown).Skip(1).FirstOrDefault() ?? Variants[0]);

    /// <summary>Shows a variant that has <paramref name="text"/> in its name, preferring the chosen one. The
    /// chosen variant comes back once it matches again.</summary>
    /// <param name="text">The text to search for.</param>
    /// <returns>Whether there is such a variant.</returns>
    public bool Search(string text)
    {
        var match = Variants.OrderByDescending(variant => variant == _chosenVariant)
            .FirstOrDefault(variant => variant.Figure.Entry!.DisplayName?.Contains(text, StringComparison.OrdinalIgnoreCase) == true);
        Show(match ?? _chosenVariant);
        return match is not null;
    }

    private void Choose(VariantViewModel variant)
    {
        _chosenVariant = variant;
        Show(variant);
    }

    private void Show(VariantViewModel shown)
    {
        foreach (var variant in Variants)
            variant.IsShown = variant == shown;
        Figure = shown.Figure;
    }

    [RelayCommand]
    private Task AddToPortal() => _addToPortal(Entry);
}
