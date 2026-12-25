using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The card of a figure.</summary>
public sealed partial class SkylanderItemView : UserControl
{
    /// <summary>Defines the <see cref="IsHighlighted"/> property.</summary>
    public static readonly StyledProperty<bool> IsHighlightedProperty =
        AvaloniaProperty.Register<SkylanderItemView, bool>(nameof(IsHighlighted));

    /// <summary>Whether the card is selected with a controller. Selecting it scrolls it into view.</summary>
    public bool IsHighlighted
    {
        get => GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
    }

    /// <summary>Creates the view.</summary>
    public SkylanderItemView()
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // The cards of a list that was just loaded have no position until the next layout pass.
        if (change.Property == IsHighlightedProperty && IsHighlighted)
            Dispatcher.UIThread.Post(() => this.BringIntoView(), DispatcherPriority.Loaded);
    }
}
