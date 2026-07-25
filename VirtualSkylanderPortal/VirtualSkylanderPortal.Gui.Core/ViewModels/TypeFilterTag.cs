using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A toggleable figure-type filter shown above the figure grid.</summary>
public sealed partial class TypeFilterTag : ObservableObject
{
    /// <summary>The figure type this chip filters by.</summary>
    public SkyObjectType Type { get; }

    /// <summary>The chip's display label.</summary>
    public string Name { get; }

    /// <summary>The chip's type icon asset path.</summary>
    public string IconPath { get; }

    /// <summary>Whether this type is currently included by the filter.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    /// <summary>Creates a chip for the given figure type.</summary>
    public TypeFilterTag(SkyObjectType type)
    {
        Type = type;
        Name = FilterTagLabelFormatter.SplitPascalCase(type.ToString());
        IconPath = SkyAssets.ResolveTypeIconPath(type);
    }
}
