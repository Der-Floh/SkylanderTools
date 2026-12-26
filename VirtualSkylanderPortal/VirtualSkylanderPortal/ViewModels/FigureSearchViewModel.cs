using CommunityToolkit.Mvvm.ComponentModel;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The search for figures by their name.</summary>
public sealed partial class FigureSearchViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;
}
