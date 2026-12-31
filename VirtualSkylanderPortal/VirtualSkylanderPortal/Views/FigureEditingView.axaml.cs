using System.ComponentModel;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Editor.ViewModels;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The pages of the Editor with a way back to the figures. Its styles only apply here, so that they don't get in the way of the app's own.
/// While a controller is in use, there is always something that has the focus.</summary>
public sealed partial class FigureEditingView : UserControl
{
    private const double ScrollStep = 100;

    private object? _page;

    public FigureEditingView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnKeyPressed, RoutingStrategies.Tunnel);
    }

    private FigureEditingViewModel? ViewModel => DataContext as FigureEditingViewModel;

    // The view and its view model live as long as the app.
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (ViewModel is not { } viewModel)
            return;

        viewModel.PropertyChanged += OnEditingChanged;
        viewModel.Pages.PropertyChanged += OnPagesChanged;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _page = ViewModel?.Pages.CurrentPage;

        // The keys only work while something in the view has the focus.
        if (ViewModel?.IsNavigating == true)
            PagesView.FocusPage();
        else
            Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Loaded);
    }

    private void OnEditingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FigureEditingViewModel.IsNavigating) && ViewModel?.IsNavigating == true)
            PagesView.FocusPage();
    }

    // The control that had the focus is gone with its page.
    private void OnPagesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EditorPagesViewModel.CurrentPage) || ViewModel is not { } viewModel || viewModel.Pages.CurrentPage == _page)
            return;

        _page = viewModel.Pages.CurrentPage;
        if (viewModel.IsNavigating)
            PagesView.FocusPage();
    }

    private void OnKeyPressed(object? sender, KeyEventArgs e)
    {
        if (e.KeyDeviceType == KeyDeviceType.Gamepad)
            e.Handled = TryFindFocus(e) || TryUseField(e) || TryScroll(e);
    }

    // The view itself gets the focus when a control that had it is disabled, for example the button to save.
    private bool TryFindFocus(KeyEventArgs e)
    {
        if (e.Source != this || e.Key is not (Key.Up or Key.Down or Key.Left or Key.Right))
            return false;

        PagesView.FocusPage();
        return true;
    }

    // Avalonia expects these fields to be typed into.
    private bool TryUseField(KeyEventArgs e)
    {
        switch (e.Source)
        {
            case NumericUpDown number when e.Key is Key.Left or Key.Right:
                var step = e.Key == Key.Left ? -number.Increment : number.Increment;
                number.Value = Math.Clamp((number.Value ?? 0) + step, number.Minimum, number.Maximum);
                return true;
            case TextBox text when e.Key == Key.Enter && text.FindAncestorOfType<CalendarDatePicker>() is { } date:
                date.IsDropDownOpen = true;
                return true;
            case TextBox when e.Key is Key.Left or Key.Right:
                TopLevel.GetTopLevel(this)?.FocusManager?.TryMoveFocus(e.Key == Key.Left ? NavigationDirection.Left : NavigationDirection.Right);
                return true;
            default:
                return false;
        }
    }

    // Dropdowns are not a part of the view, and scroll by themselves.
    private bool TryScroll(KeyEventArgs e)
    {
        if (e.Key is not (Key.PageUp or Key.PageDown) || e.Source is not Visual source || (source != this && !this.IsVisualAncestorOf(source)))
            return false;

        PagesView.ScrollPage(e.Key == Key.PageUp ? -ScrollStep : ScrollStep);
        return true;
    }
}
