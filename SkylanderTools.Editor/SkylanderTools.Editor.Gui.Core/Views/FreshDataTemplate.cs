using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Metadata;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>A data template that creates new controls for every view model. Avalonia's own one reuses them,
/// and a reused dropdown writes its old selection into the next view model.</summary>
public sealed class FreshDataTemplate : ITypedDataTemplate
{
    /// <summary>The type of the view models this template is for.</summary>
    [DataType]
    public Type? DataType { get; set; }

    /// <summary>The controls to create.</summary>
    [Content]
    [TemplateContent]
    public object? Content { get; set; }

    /// <inheritdoc/>
    public bool Match(object? data) => DataType?.IsInstanceOfType(data) == true;

    /// <inheritdoc/>
    public Control? Build(object? param) => TemplateContent.Load(Content)?.Result;
}
