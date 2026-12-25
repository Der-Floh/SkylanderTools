using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Views;

public sealed partial class ConfirmDialogView : UserControl
{
    public ConfirmDialogView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        CancelButton.Focus();
    }
}
