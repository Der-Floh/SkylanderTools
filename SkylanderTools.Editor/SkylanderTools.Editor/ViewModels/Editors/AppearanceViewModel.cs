using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The appearance of an Imaginator, except for its battle class.</summary>
public sealed class AppearanceViewModel : ObservableObject
{
    private const string SizeGroup = "Body size";
    private const string BodyGroup = "Body";
    private const string GearGroup = "Gear";
    private const string ColorGroup = "Colours";
    private const string PowerGroup = "Powers and sound";

    private static readonly IReadOnlyList<string> GroupOrder = [SizeGroup, BodyGroup, GearGroup, ColorGroup, PowerGroup];

    private static readonly HashSet<string> SizeFields = ["Lower Body Scale", "Upper Body Scale", "Height", "Muscle Scale", "Head Scale", "Tail Width"];
    private static readonly HashSet<string> BodyFields = ["Head", "Torso", "Arms", "Legs/Tasset", "Tail", "Eyes"];
    private static readonly HashSet<string> GearFields = ["Primary Weapon", "Secondary Weapon", "Backpack", "Headgear", "Leg Guards", "Arm Guards", "Shoulder Guards", "Ears"];

    /// <summary>Raised whenever a value was changed.</summary>
    public event Action? Changed;

    /// <param name="appearance">The appearance under edit.</param>
    public AppearanceViewModel(CyosAppearance appearance)
    {
        var values = Enumerable.Range(0, CyosAppearance.Schema.Count)
            .Where(index => CyosAppearance.Schema[index].Name != CyosAppearance.BattleClassField)
            .Select(index => new AppearanceValueViewModel(appearance, index))
            .ToLookup(value => FindGroup(value.Name));
        Groups = [.. GroupOrder.Select(group => new AppearanceGroupViewModel(group, [.. values[group]], hasSliders: group == SizeGroup))];

        foreach (var value in Groups.SelectMany(group => group.Values))
            value.PropertyChanged += (_, _) => Changed?.Invoke();
    }

    public IReadOnlyList<AppearanceGroupViewModel> Groups { get; }

    public string Summary => $"{Groups.Sum(group => group.Values.Count)} values";

    private static string FindGroup(string field) => field switch
    {
        _ when SizeFields.Contains(field) => SizeGroup,
        _ when BodyFields.Contains(field) => BodyGroup,
        _ when GearFields.Contains(field) => GearGroup,
        _ when field.Contains("Color", StringComparison.Ordinal) => ColorGroup,
        _ => PowerGroup,
    };
}
