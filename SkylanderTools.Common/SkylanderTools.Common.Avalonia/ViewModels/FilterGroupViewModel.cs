using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>Filters that belong together, for example all elements. Items of any selected kind match, and as long as none is
/// selected, all of them do.</summary>
public sealed partial class FilterGroupViewModel : ObservableObject
{
    private bool _isClearing;

    /// <summary>Raised when other items match.</summary>
    public event Action? Changed;

    public FilterGroupViewModel(IReadOnlyList<FilterTagViewModel> tags) => Tags = tags;

    /// <summary>The filters to choose from. New ones take over the selection of those before.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUseful), nameof(HasSelection))]
    public partial IReadOnlyList<FilterTagViewModel> Tags { get; set; } = [];

    /// <summary>Whether there is anything to choose between.</summary>
    public bool IsUseful => Tags.Count > 1;

    public bool HasSelection => Tags.Any(tag => tag.IsSelected);

    /// <summary>Whether items of a kind are shown.</summary>
    public bool Matches(object? kind) => !HasSelection || Tags.Any(tag => tag.IsSelected && tag.Kind.Equals(kind));

    public void Clear()
    {
        _isClearing = true;
        foreach (var tag in Tags)
            tag.IsSelected = false;
        _isClearing = false;
        OnSelectionChanged();
    }

    partial void OnTagsChanged(IReadOnlyList<FilterTagViewModel> oldValue, IReadOnlyList<FilterTagViewModel> newValue)
    {
        foreach (var tag in oldValue)
            tag.PropertyChanged -= OnTagChanged;
        foreach (var tag in newValue)
        {
            tag.IsSelected |= oldValue.Any(old => old.IsSelected && old.Kind.Equals(tag.Kind));
            tag.PropertyChanged += OnTagChanged;
        }
    }

    private void OnTagChanged(object? sender, PropertyChangedEventArgs e) => OnSelectionChanged();

    private void OnSelectionChanged()
    {
        if (_isClearing)
            return;

        OnPropertyChanged(nameof(HasSelection));
        Changed?.Invoke();
    }
}
