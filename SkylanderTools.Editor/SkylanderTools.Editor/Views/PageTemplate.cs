using System.Runtime.CompilerServices;

using Avalonia.Controls;

namespace SkylanderTools.Editor.Views;

/// <summary>The template of a page. Its view lives as long as the view model, so that the page is as it was left when it is shown
/// again, for example at the same scroll position. It must only be used in one place.</summary>
public sealed class PageTemplate : FreshDataTemplate
{
    private readonly ConditionalWeakTable<object, Control> _views = [];

    /// <inheritdoc/>
    public override Control? Build(object? param) => param is null ? null : _views.GetValue(param, CreateView);

    // Without a view model of its own, the view would lose everything it shows while it waits.
    private Control CreateView(object viewModel)
    {
        var view = base.Build(viewModel)!;
        view.DataContext = viewModel;
        return view;
    }
}
