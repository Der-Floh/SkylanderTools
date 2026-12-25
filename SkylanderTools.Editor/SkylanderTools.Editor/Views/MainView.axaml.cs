using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

using SkylanderTools.Editor.ViewModels;

namespace SkylanderTools.Editor.Views;

/// <summary>The editor's content: app bar, navigation, the open figure and its pages. Figure files can be dropped anywhere on it.</summary>
public sealed partial class MainView : UserControl
{
    private const string DragOverClass = "drag-over";

    private decimal? _emptiedValue;

    public MainView()
    {
        InitializeComponent();
        AddHandler(NumericUpDown.ValueChangedEvent, OnNumberChanged);
        AddHandler(LostFocusEvent, OnFieldLeft, handledEventsToo: true);
    }

    private FigureDocumentViewModel Document => ((MainViewModel)DataContext!).Document;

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
        Classes.Set(DragOverClass, isAccepted);
        e.DragEffects = isAccepted ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => Classes.Remove(DragOverClass);

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        Classes.Remove(DragOverClass);
        if (GetFigureFile(e) is { } file)
            await Document.OpenAsync(file);
    }

    // Browsers only reveal the dragged files once they are dropped.
    private bool IsAccepted(DragEventArgs e)
        => OperatingSystem.IsBrowser() ? e.DataTransfer.Contains(DataFormat.File) : GetFigureFile(e) is not null;

    private IStorageFile? GetFigureFile(DragEventArgs e)
        => e.DataTransfer.TryGetFiles() is [IStorageFile file] && Document.CanOpen(file.Name) ? file : null;
}
