using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>An entry of an app's navigation.</summary>
/// <param name="title">Its label.</param>
/// <param name="iconKey">The resource key of its icon.</param>
public partial class NavigationItemViewModel(string title, string iconKey) : ObservableObject
{
    public string IconKey => iconKey;

    [ObservableProperty]
    public partial string Title { get; set; } = title;

    /// <summary>The path of a symbol to show instead of the icon, or <see langword="null"/>.</summary>
    [ObservableProperty]
    public partial string? Symbol { get; set; }

    /// <summary>Whether there is anything to show for it right now.</summary>
    [ObservableProperty]
    public partial bool IsAvailable { get; set; } = true;
}
