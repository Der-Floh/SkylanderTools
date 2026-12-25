using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>One kind of figures to filter by.</summary>
/// <param name="name">The name shown to the user.</param>
/// <param name="symbol">The path of its symbol.</param>
/// <param name="appliesTo">Tells whether a figure is of this kind.</param>
public sealed partial class FilterTagViewModel(string name, string symbol, Func<SkyObjectEntry, bool> appliesTo) : ObservableObject
{
    public string Name => name;

    public string Symbol => symbol;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public bool AppliesTo(SkyObjectEntry entry) => appliesTo(entry);
}
