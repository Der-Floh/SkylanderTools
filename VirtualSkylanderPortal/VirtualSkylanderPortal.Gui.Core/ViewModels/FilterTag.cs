using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>A toggleable element filter shown above the figure grid.</summary>
public sealed partial class FilterTag : ObservableObject
{
    /// <summary>The element this chip filters by.</summary>
    public SkylanderElement Element { get; }

    /// <summary>The chip's display label.</summary>
    public string Name { get; }

    /// <summary>The chip's element icon asset path.</summary>
    public string IconPath { get; }

    /// <summary>Whether this element is currently included by the filter.</summary>
    [ObservableProperty]
    public partial bool IsEnabled { get; set; } = true;

    /// <summary>Creates a chip for the given element.</summary>
    public FilterTag(SkylanderElement element)
    {
        Element = element;
        Name = element.ToString();
        IconPath = SkyAssets.ResolveElementIconPath(element);
    }
}
