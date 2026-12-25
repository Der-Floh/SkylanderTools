using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A chip above the figures that shows or hides one kind of them.</summary>
/// <param name="value">The name of the kind, e.g. "TrapMaster".</param>
/// <param name="iconPath">The path of the chip's symbol.</param>
/// <param name="hasOwnColors">Whether the symbol keeps its colors instead of taking those of the theme.</param>
/// <param name="appliesTo">Tells whether a figure is of this kind.</param>
public sealed partial class FilterTagViewModel(string value, string iconPath, bool hasOwnColors, Func<SkyObjectEntry, bool> appliesTo) : ObservableObject
{
    private static readonly Regex WordBoundary = new("(?<=[a-z])(?=[A-Z])");

    /// <summary>The text on the chip.</summary>
    public string Name { get; } = WordBoundary.Replace(value, " ");

    /// <summary>The path of the chip's symbol.</summary>
    public string IconPath => iconPath;

    /// <summary>Whether the symbol keeps its colors instead of taking those of the theme.</summary>
    public bool HasOwnColors => hasOwnColors;

    /// <summary>Whether figures of this kind are shown.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    /// <summary>Whether this chip hides <paramref name="entry"/>.</summary>
    public bool Hides(SkyObjectEntry entry) => !IsEnabled && appliesTo(entry);
}

/// <summary>Chips that belong together, e.g. all elements.</summary>
/// <param name="Tags">The chips.</param>
public sealed record FilterGroup(IReadOnlyList<FilterTagViewModel> Tags);
