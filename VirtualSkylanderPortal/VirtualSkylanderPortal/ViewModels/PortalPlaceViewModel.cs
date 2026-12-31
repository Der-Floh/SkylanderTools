using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>A place on the portal.</summary>
/// <param name="index">The zero-based position of the place.</param>
/// <param name="remove">Takes the figure off a place.</param>
/// <param name="swap">Lets the user pick another half for the figure on a place.</param>
/// <param name="edit">Lets the user edit the figure on a place.</param>
public sealed partial class PortalPlaceViewModel(
    int index,
    Func<PortalPlaceViewModel, Task> remove,
    Action<PortalPlaceViewModel, SwapForceHalf> swap,
    Action<PortalPlaceViewModel> edit) : ObservableObject, IFigureSource
{
    /// <summary>The zero-based position of the place.</summary>
    public int Index => index;

    /// <summary>The position as people count it.</summary>
    public int Number { get; } = index + 1;

    /// <summary>The figure on the place, or <see langword="null"/> if it is empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Name), nameof(IsOccupied), nameof(HasHalves), nameof(RemoveLabel), nameof(SwapTopLabel), nameof(SwapBottomLabel))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(SwapCommand), nameof(EditCommand))]
    public partial FigureItem? Figure { get; set; }

    /// <summary>Whether the figure was loaded from the files of the app.</summary>
    public bool IsFromApp { get; set; }

    /// <summary>The name of whoever is inside the figure, or else that of the figure.</summary>
    public string? Name => Figure?.Content?.Name ?? Figure?.Name;

    /// <summary>The half that the user is picking another one for, or <see langword="null"/> if there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTopSwapped), nameof(IsBottomSwapped))]
    public partial SwapForceHalf? SwappedHalf { get; set; }

    /// <summary>Whether there is a figure on the place.</summary>
    public bool IsOccupied => Figure is not null;

    /// <summary>Whether there is a SWAP Force figure on the place, the halves of which can be swapped.</summary>
    public bool HasHalves => Figure?.SwapForce is not null;

    public bool IsTopSwapped => SwappedHalf is SwapForceHalf.Top;

    public bool IsBottomSwapped => SwappedHalf is SwapForceHalf.Bottom;

    public string? RemoveLabel => Figure is null ? null : $"Take {Name} off the portal";

    public string SwapTopLabel => GetSwapLabel("top", Figure?.SwapForce?.Top);

    public string SwapBottomLabel => GetSwapLabel("bottom", Figure?.SwapForce?.Bottom);

    /// <summary>Tells which half a figure takes when it is dropped here, or <see langword="null"/> if it takes the whole place.</summary>
    /// <param name="source">What the figure is dragged from.</param>
    /// <param name="isAboveCenter">Whether the pointer is on the upper half of the place.</param>
    public SwapForceHalf? FindDropHalf(IFigureSource source, bool isAboveCenter)
    {
        if (source == this || !HasHalves || source.Figure?.SwapForce is null)
            return null;
        return isAboveCenter ? SwapForceHalf.Top : SwapForceHalf.Bottom;
    }

    [RelayCommand(CanExecute = nameof(IsOccupied))]
    private Task Remove() => remove(this);

    [RelayCommand(CanExecute = nameof(HasHalves))]
    private void Swap(SwapForceHalf half) => swap(this, half);

    [RelayCommand(CanExecute = nameof(IsOccupied))]
    private void Edit() => edit(this);

    private static string GetSwapLabel(string half, SkylanderEntry? current)
        => current is null ? $"Pick a {half} half" : $"Swap the {half} half of {current.WholeName}";
}
