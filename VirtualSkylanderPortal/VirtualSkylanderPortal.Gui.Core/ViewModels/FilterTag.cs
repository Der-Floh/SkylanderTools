using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A toggleable element filter shown above the figure grid.</summary>
/// <remarks>Creates a chip for the given element.</remarks>
public sealed partial class FilterTag(SkylanderElement element) : ObservableObject
{
    /// <summary>The element this chip filters by.</summary>
    public SkylanderElement Element { get; } = element;

    /// <summary>The chip's display label.</summary>
    public string Name { get; } = element.ToString();

    /// <summary>The chip's element icon asset path.</summary>
    public string IconPath { get; } = SkyAssets.ResolveElementIconPath(element);

    /// <summary>Whether this element is currently included by the filter.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;
}
