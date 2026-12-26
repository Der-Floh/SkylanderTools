using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>A kind of items to filter a list by.</summary>
/// <param name="kind">What the items of this kind have in common.</param>
/// <param name="name">The name shown to the user.</param>
/// <param name="symbol">The path of its symbol.</param>
public sealed partial class FilterTagViewModel(object kind, string name, string symbol) : ObservableObject
{
    public object Kind => kind;

    public string Name => name;

    public string Symbol => symbol;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
