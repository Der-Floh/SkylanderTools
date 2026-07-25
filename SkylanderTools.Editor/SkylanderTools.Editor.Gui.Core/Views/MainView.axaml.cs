using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Platform.Storage;

using SkylanderTools.Common.Avalonia.Utilities;
using SkylanderTools.Editor.Gui.Core.Constants;
using SkylanderTools.Editor.Gui.Core.ViewModels;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>The editor's main content view (figure header, stats, upgrade tree, and file drop target).</summary>
public sealed partial class MainView : UserControl
{
    /// <summary>Design-time constructor - real usage always goes through DI.</summary>
    public MainView() : this(new MainViewModel()) { }

    /// <summary>Creates the view bound to <paramref name="viewModel"/>.</summary>
    public MainView(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void OnPickFileDragEnter(object? sender, DragEventArgs e)
    {
        if (sender is Border border && IsAcceptableDrag(e))
            border[!Border.BorderBrushProperty] = new DynamicResourceExtension("AccentColor");
    }

    private void OnPickFileDragLeave(object? sender, DragEventArgs e)
    {
        if (sender is Border border)
            border[!Border.BorderBrushProperty] = new DynamicResourceExtension("BorderColor");
    }

    private void OnPickFileDragOver(object? sender, DragEventArgs e)
        => e.DragEffects = IsAcceptableDrag(e) ? DragDropEffects.Copy : DragDropEffects.None;

    private async void OnPickFileDrop(object? sender, DragEventArgs e)
    {
        if (sender is Border border)
            border[!Border.BorderBrushProperty] = new DynamicResourceExtension("BorderColor");

        var file = GetSingleAcceptedFile(e);
        if (file is null || DataContext is not MainViewModel viewModel)
            return;

        await viewModel.LoadFileAsync(file);
    }

    // Browsers can't read dragged file contents until drop, so on browser only check that a file is
    // being dragged; native platforms can filter by extension already at hover.
    private static bool IsAcceptableDrag(DragEventArgs e)
        => PlatformInfo.IsBrowser
            ? e.DataTransfer.Formats.Contains(DataFormat.File)
            : GetSingleAcceptedFile(e) is not null;

    private static IStorageFile? GetSingleAcceptedFile(DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File))
            return null;

        var files = e.DataTransfer.TryGetFiles()?.OfType<IStorageFile>().ToArray();
        if (files is null || files.Length != 1)
            return null;

        var file = files[0];
        return SupportedFileExtensions.IsAccepted(file.Name) ? file : null;
    }
}
