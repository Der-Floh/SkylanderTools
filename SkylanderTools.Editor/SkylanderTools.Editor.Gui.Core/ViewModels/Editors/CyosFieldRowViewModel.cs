using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>One value of an Imaginator's appearance.</summary>
/// <param name="appearance">The appearance under edit.</param>
/// <param name="index">The position of the value in the schema.</param>
public sealed class CyosFieldRowViewModel(CyosAppearance appearance, int index) : ObservableObject
{
    private readonly CyosField _field = CyosAppearance.Schema[index];

    /// <summary>The name of the value.</summary>
    public string Name => _field.Name;

    /// <summary>The highest value that fits into the figure's data.</summary>
    public int Maximum => (1 << _field.Bits) - 1;

    /// <summary>The value.</summary>
    public int Value
    {
        get => appearance.Values[index];
        set => SetProperty(appearance.Values[index], value, appearance.Values, (values, newValue) => values[index] = newValue);
    }
}
