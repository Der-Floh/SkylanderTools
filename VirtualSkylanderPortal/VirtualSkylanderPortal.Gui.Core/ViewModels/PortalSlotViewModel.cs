using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A slot of the portal.</summary>
/// <param name="index">The zero-based position of the slot.</param>
/// <param name="remove">Removes the figure from a slot.</param>
public sealed partial class PortalSlotViewModel(int index, Func<PortalSlotViewModel, Task> remove) : ObservableObject, IFigureSource
{
    /// <summary>The zero-based position of the slot.</summary>
    public int Index => index;

    /// <summary>The figure on the slot, or <see langword="null"/> if it is empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOccupied))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial FigureItem? Figure { get; set; }

    /// <summary>Whether there is a figure on the slot.</summary>
    public bool IsOccupied => Figure is not null;

    [RelayCommand(CanExecute = nameof(IsOccupied))]
    private Task Remove() => remove(this);
}
