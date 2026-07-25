using Avalonia.Controls;
using Avalonia.Controls.Templates;

using SkylanderTools.Common.Avalonia.DependencyInjection;

namespace SkylanderTools.Common.Avalonia.Mvvm;

/// <summary>Maps a view model to its view by naming convention (<c>...ViewModels.FooViewModel</c> to
/// <c>...Views.FooView</c>) and resolves the view from DI.</summary>
public sealed class ViewLocator : IDataTemplate
{
    /// <summary>Resolves the view for <paramref name="param"/>, or a placeholder when the view type
    /// can't be found.</summary>
    public Control? Build(object? param)
    {
        if (param?.GetType().FullName is not { } viewModelName)
            return null;

        var name = viewModelName.Replace("ViewModel", "View");
        var type = Type.GetType(name);

        if (type is not null)
        {
            return (Control?)AppServiceProvider.Services.GetService(type)
                ?? throw new InvalidOperationException($"View {type.Name} is not registered in DI.");
        }

        return new TextBlock { Text = "Not Found: " + name };
    }

    /// <summary>Whether this locator applies to <paramref name="data"/> (any app view model).</summary>
    public bool Match(object? data)
        => data is IViewModelBase;
}
