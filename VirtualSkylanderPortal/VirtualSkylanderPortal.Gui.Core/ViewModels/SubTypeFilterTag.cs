using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A toggleable subtype filter shown above the figure grid, scoped to one <see cref="Type"/>.
/// A <see cref="SubTypeTag"/> of <see langword="null"/> represents the ordinary (no-subtype) figures
/// of that type, so they can be filtered independently of the named subtypes.</summary>
public sealed partial class SubTypeFilterTag : ObservableObject
{
    /// <summary>The figure type this subtype chip is scoped to.</summary>
    public SkyObjectType Type { get; }

    /// <summary>The raw subtype enum value's string form (e.g. "Giant"), or <see langword="null"/> for
    /// the ordinary figures of <see cref="Type"/>.</summary>
    public string? SubTypeTag { get; }

    /// <summary>The chip's display label.</summary>
    public string Name { get; }

    /// <summary>The chip's icon asset path.</summary>
    public string IconPath { get; }

    /// <summary>Whether this subtype is currently included by the filter.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    /// <summary>Creates a chip for a named subtype, e.g. "Giant".</summary>
    public SubTypeFilterTag(SkyObjectType type, string subTypeTag)
    {
        Type = type;
        SubTypeTag = subTypeTag;
        Name = FilterTagLabelFormatter.SplitPascalCase(subTypeTag);
        IconPath = SkyAssets.ResolveSubTypeIconPath(subTypeTag);
    }

    /// <summary>Creates the ordinary "no subtype" chip for a type, labelled and iconed by that type.</summary>
    public SubTypeFilterTag(SkyObjectType type)
    {
        Type = type;
        SubTypeTag = null;
        Name = FilterTagLabelFormatter.SplitPascalCase(type.ToString());
        IconPath = SkyAssets.ResolveTypeIconPath(type);
    }
}
