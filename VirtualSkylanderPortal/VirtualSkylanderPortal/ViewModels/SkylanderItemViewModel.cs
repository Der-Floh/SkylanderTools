using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The card of a character, showing one of its variants.</summary>
public sealed partial class SkylanderItemViewModel : ObservableObject, IFigureSource
{
    private readonly SkylanderPortalViewModel _portal;
    private VariantViewModel _chosenVariant;

    /// <summary>The variants to choose from.</summary>
    public IReadOnlyList<VariantViewModel> Variants { get; }

    /// <summary>Whether there is more than one variant.</summary>
    public bool HasVariants => Variants.Count > 1;

    /// <summary>The figure that the card shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Entry), nameof(VariantHint))]
    public partial FigureItem Figure { get; private set; }

    /// <summary>The catalog entry of the figure that the card shows.</summary>
    public SkyObjectEntry Entry => Figure.Entry!;

    /// <summary>Which variant is shown, and how many others there are.</summary>
    public string VariantHint => $"Variant: {Variants.First(variant => variant.IsShown).Label} ({Variants.Count} to choose from)";

    /// <summary>Whether the shown figure is on the portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleLabel))]
    public partial bool IsPlaced { get; private set; }

    public string ToggleLabel => IsPlaced ? "Take off the portal" : "Put on the portal";

    /// <summary>Whether the card is selected with a controller.</summary>
    [ObservableProperty]
    public partial bool IsHighlighted { get; set; }

    /// <summary>Creates the card.</summary>
    /// <param name="group">The character with its variants.</param>
    /// <param name="portal">The portal that the card puts its figure on.</param>
    public SkylanderItemViewModel(FigureGroup group, SkylanderPortalViewModel portal)
    {
        _portal = portal;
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

    /// <summary>Checks again whether the shown figure is on the portal.</summary>
    public void UpdatePlaced() => IsPlaced = _portal.Contains(Entry);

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
        UpdatePlaced();
    }

    // The portal works through its requests one after another, so a quick second click only has to wait its turn.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task Toggle() => _portal.ToggleAsync(Entry);
}
