using SkylanderTools.Common.Avalonia.ViewModels;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>An entry of the navigation that opens a page.</summary>
/// <param name="page">The page it opens.</param>
/// <param name="title">Its label.</param>
/// <param name="iconKey">The resource key of its icon.</param>
public sealed class PageItemViewModel(EditorPage page, string title, string iconKey) : NavigationItemViewModel(title, iconKey)
{
    public EditorPage Page => page;
}
