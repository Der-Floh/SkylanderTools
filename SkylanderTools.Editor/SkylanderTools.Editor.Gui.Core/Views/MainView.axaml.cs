using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Utilities;
using SkylanderTools.Editor.Gui.Core.ViewModels;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>The editor's content: the drop target for files, the header, the editor panel and the buttons.</summary>
public sealed partial class MainView : UserControl
{
    private const string DragOverClass = "dragOver";

    private decimal? _emptiedValue;

    /// <summary>Creates the view.</summary>
    public MainView()
    {
        InitializeComponent();
        AddHandler(NumericUpDown.ValueChangedEvent, OnNumberChanged);
        AddHandler(LostFocusEvent, OnFieldLeft, handledEventsToo: true);
    }

    private void OnNumberChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (e.NewValue is null)
            _emptiedValue = e.OldValue;
    }

    // An empty number field doesn't change the figure, so it shows its value again once it is left.
    private void OnFieldLeft(object? sender, RoutedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<NumericUpDown>() is { Value: null } field)
            field.SetCurrentValue(NumericUpDown.ValueProperty, _emptiedValue);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var isAccepted = IsAccepted(e);
        DropArea.Classes.Set(DragOverClass, isAccepted);
        e.DragEffects = isAccepted ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => DropArea.Classes.Remove(DragOverClass);

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        DropArea.Classes.Remove(DragOverClass);
        if (GetFigureFile(e) is { } file)
            await ViewModel.OpenAsync(file);
    }

    private MainViewModel ViewModel => (MainViewModel)DataContext!;

    // Browsers only reveal the dragged files once they are dropped.
    private bool IsAccepted(DragEventArgs e)
        => PlatformInfo.IsBrowser ? e.DataTransfer.Contains(DataFormat.File) : GetFigureFile(e) is not null;

    private IStorageFile? GetFigureFile(DragEventArgs e)
        => e.DataTransfer.TryGetFiles() is [IStorageFile file] && ViewModel.CanOpen(file.Name) ? file : null;
}
