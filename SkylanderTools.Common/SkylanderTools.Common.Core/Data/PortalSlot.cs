using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Data;

/// <summary>One physical slot on the portal, holding the figure currently placed on it, if any.</summary>
public sealed partial class PortalSlot : ObservableObject
{
    /// <summary>The slot's position on the portal.</summary>
    public int SlotIndex { get; set; }

    /// <summary>The figure currently placed on this slot, or <see langword="null"/> if empty.</summary>
    [ObservableProperty]
    public partial SkyObject? SkyObject { get; set; }
}
