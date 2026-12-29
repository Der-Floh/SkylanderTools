using System.Runtime.CompilerServices;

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

    private readonly ConditionalWeakTable<object, StrongBox<Vector>> _pageOffsets = [];
    private decimal? _emptiedValue;

    public MainView()
    {
        InitializeComponent();
        AddHandler(NumericUpDown.ValueChangedEvent, OnNumberChanged);
        AddHandler(LostFocusEvent, OnFieldLeft, handledEventsToo: true);
    }

    private FigureDocumentViewModel Document => ((MainViewModel)DataContext!).Document;

    // In the narrow layout, one scroll viewer is around all pages. Each page has its own place in it and starts at the top.
    private void OnPageHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ContentProperty)
            return;

        if (e.OldValue is not null)
            _pageOffsets.AddOrUpdate(e.OldValue, new(Body.Offset));
        Body.Offset = default;
        if (e.NewValue is not null && _pageOffsets.TryGetValue(e.NewValue, out var offset))
            ScrollAfterLayout(offset.Value);
    }

    private void ScrollAfterLayout(Vector offset)
    {
        Body.LayoutUpdated += OnLayoutUpdated;

        void OnLayoutUpdated(object? sender, EventArgs e)
        {
            Body.LayoutUpdated -= OnLayoutUpdated;
            Body.Offset = offset;
        }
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
        Classes.Set(DragOverClass, isAccepted);
        e.DragEffects = isAccepted ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => Classes.Remove(DragOverClass);

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        Classes.Remove(DragOverClass);
        if (GetFigureFiles(e) is { } files)
            await Document.OpenAsync(files);
    }

    // Browsers only reveal the dragged files once they are dropped.
    private bool IsAccepted(DragEventArgs e)
        => OperatingSystem.IsBrowser() ? e.DataTransfer.Contains(DataFormat.File) : GetFigureFiles(e) is not null;

    private IReadOnlyList<IStorageFile>? GetFigureFiles(DragEventArgs e)
    {
        var items = e.DataTransfer.TryGetFiles() ?? [];
        var files = items.OfType<IStorageFile>().Where(file => Document.CanOpen(file.Name)).ToList();
        return files.Count > 0 && files.Count == items.Length ? files : null;
    }
}
