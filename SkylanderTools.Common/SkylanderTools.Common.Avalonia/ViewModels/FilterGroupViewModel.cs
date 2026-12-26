using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>Filters that belong together, for example all elements. Items of any selected kind match, and as long as none is
/// selected, all of them do.</summary>
public sealed class FilterGroupViewModel : ObservableObject
{
    private bool _isClearing;

    /// <summary>Raised when other items match.</summary>
    public event Action? Changed;

    public FilterGroupViewModel(IReadOnlyList<FilterTagViewModel> tags)
    {
        Tags = tags;
        foreach (var tag in tags)
            tag.PropertyChanged += (_, _) => OnTagChanged();
    }

    public IReadOnlyList<FilterTagViewModel> Tags { get; }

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
        OnTagChanged();
    }

    private void OnTagChanged()
    {
        if (_isClearing)
            return;

        OnPropertyChanged(nameof(HasSelection));
        Changed?.Invoke();
    }
}
