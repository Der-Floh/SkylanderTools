using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;

using SkylanderTools.Editor.ViewModels;

namespace SkylanderTools.Editor.Views;

/// <summary>The editor's content: app bar, and the open figure with its pages. Figure files can be dropped anywhere on it.</summary>
public sealed partial class MainView : UserControl
{
    private const string DragOverClass = "drag-over";

    public MainView() => InitializeComponent();

    private FigureDocumentViewModel Document => ((MainViewModel)DataContext!).Document;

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
