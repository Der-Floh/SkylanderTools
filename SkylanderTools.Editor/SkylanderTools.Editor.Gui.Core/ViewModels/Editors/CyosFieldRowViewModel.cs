using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>One editable row of a Creation Crystal's packed appearance data, bound to a single
/// <see cref="CyosAppearance"/> field.</summary>
public sealed partial class CyosFieldRowViewModel : ObservableObject
{
    private readonly CyosAppearance _appearance;
    private readonly int _index;

    /// <summary>The field's display name.</summary>
    public string Name { get; }

    /// <summary>The maximum value the field's bit width allows.</summary>
    public int Maximum { get; }

    /// <summary>Raised when the field's value changes.</summary>
    public event Action? Changed;

    /// <summary>Wraps the appearance field at <paramref name="index"/> in the schema.</summary>
    public CyosFieldRowViewModel(CyosAppearance appearance, int index)
    {
        _appearance = appearance;
        _index = index;
        var field = CyosAppearance.Schema[index];
        Name = field.Name;
        Maximum = (1 << field.Bits) - 1;
    }

    /// <summary>The field's current value.</summary>
    public int Value
    {
        get => _appearance.Values[_index];
        set
        {
            if (_appearance.Values[_index] == value)
                return;
            _appearance.Values[_index] = value;
            OnPropertyChanged();
            Changed?.Invoke();
        }
    }
}
