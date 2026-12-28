using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>One of the body sizes of an Imaginator.</summary>
/// <param name="name">The name of the size.</param>
/// <param name="appearance">The appearance under edit.</param>
/// <param name="size">Where the size is stored.</param>
public sealed class AppearanceSizeViewModel(string name, CyosAppearance appearance, CyosField size) : ObservableObject
{
    public string Name => name;

    public int Maximum => CyosAppearance.MaxSize;

    public int Value
    {
        get => appearance[size];
        set => SetProperty(appearance[size], value, appearance, (target, newValue) => target[size] = newValue);
    }
}
