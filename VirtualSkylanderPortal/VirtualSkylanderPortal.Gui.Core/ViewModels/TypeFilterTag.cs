using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A toggleable figure-type filter shown above the figure grid.</summary>
/// <remarks>Creates a chip for the given figure type.</remarks>
public sealed partial class TypeFilterTag(SkyObjectType type) : ObservableObject
{
    /// <summary>The figure type this chip filters by.</summary>
    public SkyObjectType Type { get; } = type;

    /// <summary>The chip's display label.</summary>
    public string Name { get; } = FilterTagLabelFormatter.SplitPascalCase(type.ToString());

    /// <summary>The chip's type icon asset path.</summary>
    public string IconPath { get; } = SkyAssets.ResolveTypeIconPath(type);

    /// <summary>Whether this type is currently included by the filter.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;
}
