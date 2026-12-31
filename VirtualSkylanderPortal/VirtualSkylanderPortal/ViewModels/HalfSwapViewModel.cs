using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The swap of a half of a SWAP Force figure on the portal. It lasts until the user has picked the new half, or until something else
/// happens to the figure.</summary>
/// <param name="place">The place of the figure.</param>
/// <param name="half">The half to swap.</param>
/// <param name="pick">Swaps the half for the one that was picked.</param>
/// <param name="cancel">Leaves the figure as it is.</param>
public sealed partial class HalfSwapViewModel(PortalPlaceViewModel place, SwapForceHalf half, Func<FigureChip, Task> pick, Action cancel) : ObservableObject, IFigureTarget
{
    /// <summary>The place of the figure.</summary>
    public PortalPlaceViewModel Place => place;

    /// <summary>The half to swap.</summary>
    public SwapForceHalf Half => half;

    /// <summary>The figure as it is before the swap.</summary>
    public FigureItem Figure { get; } = place.Figure!;

    public string Title => $"Pick a {(Figure.Chips.Count > 1 ? "new " : string.Empty)}{half.ToString().ToLowerInvariant()} half for {Figure.Name}";

    /// <inheritdoc/>
    public bool CanDragFigures => false;

    /// <inheritdoc/>
    public bool CanEditFigures => false;

    /// <inheritdoc/>
    /// <remarks>The swap ends before that could happen.</remarks>
    event Action? IFigureTarget.FiguresChanged { add { } remove { } }

    /// <inheritdoc/>
    public bool Contains(FigureItem figure) => Figure.Chips.Any(figure.Chip!.Matches);

    /// <inheritdoc/>
    public string GetToggleLabel(bool isInUse) => isInUse ? "Keep this half" : "Take this half";

    /// <inheritdoc/>
    public Task ToggleAsync(FigureItem figure)
    {
        if (!Contains(figure))
            return pick(figure.Chip!);

        cancel();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void Edit(FigureItem figure) => throw new NotSupportedException("The cards only show halves to pick from.");

    [RelayCommand]
    private void Cancel() => cancel();
}
