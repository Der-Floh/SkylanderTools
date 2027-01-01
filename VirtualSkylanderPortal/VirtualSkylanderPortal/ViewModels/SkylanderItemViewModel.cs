using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The card of a character, or of a half of one, showing one of its variants.</summary>
public sealed partial class SkylanderItemViewModel : ObservableObject, IFigureSource
{
    private readonly IFigureTarget _target;
    private readonly FigureCopiesViewModel? _copies;
    private VariantViewModel _chosenVariant;

    /// <summary>The variants to choose from.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVariants), nameof(VariantHint))]
    public partial IReadOnlyList<VariantViewModel> Variants { get; private set; }

    /// <summary>Whether there is more than one variant.</summary>
    public bool HasVariants => Variants.Count > 1;

    /// <summary>The figure that the card shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Entry), nameof(FullName), nameof(VariantHint), nameof(CanAdd))]
    [NotifyCanExecuteChangedFor(nameof(AddAnotherCommand))]
    public partial FigureItem Figure { get; private set; }

    /// <summary>The catalog entry of the figure that the card shows.</summary>
    public SkyObjectEntry Entry => Figure.Entry!;

    /// <summary>Everything that names the figure, for people who can't see its picture.</summary>
    public string FullName => FigureItem.Join(", ", new[] { Figure.Content is null ? null : Figure.Name, FigureItem.Join(" ", Entry.DisplayName, Figure.Label), Figure.Details, Figure.Level }.Distinct())!;

    /// <summary>Which variant is shown, and how many others there are.</summary>
    public string VariantHint => $"Variant: {Variants.First(variant => variant.IsShown).Name} ({Variants.Count} to choose from)";

    /// <summary>Whether the shown figure is in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleLabel))]
    public partial bool IsPlaced { get; private set; }

    public string ToggleLabel => _target.GetToggleLabel(IsPlaced);

    public bool CanEdit => _target.CanEditFigures;

    /// <summary>Whether there can be another figure of the same kind. Items store nothing, so it would be no different.</summary>
    public bool CanAdd => _copies is not null && Entry is not ItemEntry;

    /// <summary>Whether there is another figure of the same kind, which is still there afterwards.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    public partial bool CanDelete { get; private set; }

    FigureItem? IFigureSource.Figure => _target.CanDragFigures ? Figure : null;

    /// <summary>Whether the card is selected with a controller.</summary>
    [ObservableProperty]
    public partial bool IsHighlighted { get; set; }

    /// <summary>Creates the card.</summary>
    /// <param name="group">The character with its variants.</param>
    /// <param name="target">What the card is for.</param>
    /// <param name="copies">Creates and deletes figures of the same kind, or <see langword="null"/> if the card isn't for that.</param>
    public SkylanderItemViewModel(FigureGroup group, IFigureTarget target, FigureCopiesViewModel? copies)
    {
        _target = target;
        _copies = copies;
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
        UpdateCanDelete();
        if (group.Variants.SequenceEqual(Variants.Select(variant => variant.Figure)))
            return;

        var variants = CreateVariants(group);
        var shown = variants.Single(variant => variant.Figure.Chip == Figure.Chip);
        shown.IsShown = true;
        _chosenVariant = variants.FirstOrDefault(variant => variant.Figure.Chip == _chosenVariant.Figure.Chip) ?? shown;
        Variants = variants;
        Show(shown);
    }

    /// <summary>Chooses the variant after the shown one, or the first after the last.</summary>
    public void ChooseNextVariant()
        => Choose(Variants.SkipWhile(variant => !variant.IsShown).Skip(1).FirstOrDefault() ?? Variants[0]);

    /// <summary>Shows a variant that the search and the filters are looking for, preferring the chosen one. The
    /// chosen variant comes back once it matches again.</summary>
    /// <param name="isWanted">Whether a figure matches.</param>
    /// <returns>Whether there is such a variant.</returns>
    public bool ShowMatch(Func<FigureItem, bool> isWanted)
    {
        var match = Variants.OrderByDescending(variant => variant == _chosenVariant).FirstOrDefault(variant => isWanted(variant.Figure));
        Show(match ?? _chosenVariant);
        return match is not null;
    }

    /// <summary>Checks again whether the shown figure is in use.</summary>
    public void UpdatePlaced() => IsPlaced = _target.Contains(Figure);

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
        UpdateCanDelete();
    }

    private void UpdateCanDelete() => CanDelete = _copies?.HasOthers(Figure) == true;

    // The portal works through its requests one after another, so a quick second click only has to wait its turn.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task Toggle() => _target.ToggleAsync(Figure);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Edit() => _target.Edit(Figure);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private async Task AddAnother()
    {
        if (await _copies!.AddAsync(Figure) is not { } chip)
            return;

        if (Variants.FirstOrDefault(variant => variant.Figure.Chip == chip) is { } variant)
            Choose(variant);
        else
            _copies.TellAbout(chip);
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private async Task Delete()
    {
        var figure = Figure;
        if (!await _copies!.ConfirmDeletionAsync(figure))
            return;

        var others = Variants.Where(variant => variant.Figure.Chip != figure.Chip).ToList();
        if (others.FirstOrDefault(variant => variant.Figure.Entry == figure.Entry) is { } other)
            Choose(other);
        await _copies.DeleteAsync(figure, [.. figure.Chips.Except(others.SelectMany(variant => variant.Figure.Chips))]);
    }
}
