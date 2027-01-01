using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The card of a character, or of a half of one, showing one of its variants.</summary>
public sealed partial class SkylanderItemViewModel : ObservableObject, IFigureSource
{
    private readonly IFigureTarget _target;
    private VariantViewModel _chosenVariant;

    /// <summary>The variants to choose from.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVariants), nameof(VariantHint))]
    public partial IReadOnlyList<VariantViewModel> Variants { get; private set; }

    /// <summary>Whether there is more than one variant.</summary>
    public bool HasVariants => Variants.Count > 1;

    /// <summary>The figure that the card shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Entry), nameof(FullName), nameof(VariantHint))]
    public partial FigureItem Figure { get; private set; }

    /// <summary>The catalog entry of the figure that the card shows.</summary>
    public SkyObjectEntry Entry => Figure.Entry!;

    /// <summary>Everything that names the figure, for people who can't see its picture.</summary>
    public string FullName => string.Join(", ", new[] { Figure.Content is null ? null : Figure.Name, Entry.DisplayName, Figure.Details, Figure.Level }.OfType<string>().Distinct());

    /// <summary>Which variant is shown, and how many others there are.</summary>
    public string VariantHint => $"Variant: {Variants.First(variant => variant.IsShown).Name} ({Variants.Count} to choose from)";

    /// <summary>Whether the shown figure is in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleLabel))]
    public partial bool IsPlaced { get; private set; }

    public string ToggleLabel => _target.GetToggleLabel(IsPlaced);

    public bool CanEdit => _target.CanEditFigures;

    FigureItem? IFigureSource.Figure => _target.CanDragFigures ? Figure : null;

    /// <summary>Whether the card is selected with a controller.</summary>
    [ObservableProperty]
    public partial bool IsHighlighted { get; set; }

    /// <summary>Creates the card.</summary>
    /// <param name="group">The character with its variants.</param>
    /// <param name="target">What the card is for.</param>
    public SkylanderItemViewModel(FigureGroup group, IFigureTarget target)
    {
        _target = target;
        Variants = CreateVariants(group);
        _chosenVariant = Variants.Single(variant => variant.Figure == group.DefaultVariant);
        Figure = group.DefaultVariant;
        Show(_chosenVariant);
    }

    /// <summary>Whether any of the variants was used before.</summary>
    public bool IsUsed => Variants.Any(variant => variant.Figure.Progress is not null);

    /// <summary>Replaces the variants after the file of one of them changed. The card keeps showing the same one.</summary>
    /// <param name="group">The character with its variants, among them the one that is shown.</param>
    public void Update(FigureGroup group)
    {
        if (group.Variants.SequenceEqual(Variants.Select(variant => variant.Figure)))
            return;

        var variants = CreateVariants(group);
        var shown = variants.Single(variant => variant.Figure.Entry == Entry);
        shown.IsShown = true;
        _chosenVariant = variants.FirstOrDefault(variant => variant.Figure.Entry == _chosenVariant.Figure.Entry) ?? shown;
        Variants = variants;
        Show(shown);
    }

    /// <summary>Chooses the variant after the shown one, or the first after the last.</summary>
    public void ChooseNextVariant()
        => Choose(Variants.SkipWhile(variant => !variant.IsShown).Skip(1).FirstOrDefault() ?? Variants[0]);

    /// <summary>Shows a variant that has <paramref name="text"/> in one of its names, preferring the chosen one. The
    /// chosen variant comes back once it matches again.</summary>
    /// <param name="text">The text to search for.</param>
    /// <returns>Whether there is such a variant.</returns>
    public bool Search(string text)
    {
        var match = Variants.OrderByDescending(variant => variant == _chosenVariant)
            .FirstOrDefault(variant => GetNames(variant.Figure).Any(name => name?.Contains(text, StringComparison.OrdinalIgnoreCase) == true));
        Show(match ?? _chosenVariant);
        return match is not null;
    }

    /// <summary>Checks again whether the shown figure is in use.</summary>
    public void UpdatePlaced() => IsPlaced = _target.Contains(Figure);

    private static IEnumerable<string?> GetNames(FigureItem figure) => [figure.Entry!.DisplayName, figure.Name, figure.Details];

    private IReadOnlyList<VariantViewModel> CreateVariants(FigureGroup group) => [.. group.Variants.Select(variant => new VariantViewModel(variant, Choose))];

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
    private Task Toggle() => _target.ToggleAsync(Figure);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Edit() => _target.Edit(Figure);
}
