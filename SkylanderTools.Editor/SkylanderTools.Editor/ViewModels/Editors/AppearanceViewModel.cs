using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The appearance of a self-made Imaginator: its parts and their colours, its powers and sounds. What it holds in its second
/// hand depends only on the battle class and isn't shown.</summary>
public sealed class AppearanceViewModel : ObservableObject
{
    private const string NotSet = "Not set";

    private readonly CyosAppearance _appearance;
    private readonly IFigureCatalogService _catalog;
    private readonly IReadOnlyList<FigureOption> _colors;
    private readonly AppearancePartViewModel _head;
    private readonly AppearancePartViewModel _weapon;
    private readonly AppearancePartViewModel _weaponPower;
    private readonly AppearancePartViewModel _elementalPower;
    private readonly AppearancePartViewModel _secretTechnique;
    private readonly AppearancePartViewModel _catchphraseStart;
    private readonly AppearancePartViewModel _catchphraseEnd;

    /// <summary>Raised whenever something was changed.</summary>
    public event Action? Changed;

    /// <param name="appearance">The appearance under edit.</param>
    /// <param name="element">The element of the Imaginator.</param>
    /// <param name="catalog">Provides the names and choices.</param>
    public AppearanceViewModel(CyosAppearance appearance, SkylanderElement? element, IFigureCatalogService catalog)
    {
        _appearance = appearance;
        _catalog = catalog;
        var options = catalog.GetImaginatorOptions();
        var classOptions = catalog.GetBattleClassOptions(appearance.BattleClass);
        _colors = options.Colors;

        _head = CreatePart("Head", CyosField.Head, options.Heads,
            CreateColor("Skin", CyosField.HeadSkinColor), CreateColor("Second skin colour", CyosField.HeadSecondSkinColor),
            CreateColor("Colour 1", CyosField.HeadColor1), CreateColor("Colour 2", CyosField.HeadColor2), CreateColor("Colour 3", CyosField.HeadColor3));
        _weapon = CreatePart("Weapon", CyosField.Weapon, classOptions.Weapons);
        _weaponPower = CreatePart("Weapon Power", CyosField.WeaponPower, classOptions.WeaponPowers);
        _elementalPower = CreatePart("Elemental Power", CyosField.ElementalPower, catalog.GetElementalPowers(element));
        _secretTechnique = CreatePart("Secret Technique", CyosField.SecretTechnique, classOptions.SecretTechniques);
        _catchphraseStart = CreatePart("Catchphrase start", CyosField.CatchphraseStart, options.CatchphraseStarts);
        _catchphraseEnd = CreatePart("Catchphrase end", CyosField.CatchphraseEnd, options.CatchphraseEnds);

        Groups =
        [
            new("Body",
            [
                _head,
                CreatePart("Eyes", CyosField.Eyes, options.Eyes, CreateColor("Pupils", CyosField.PupilColor), CreateColor("Whites", CyosField.EyeWhiteColor)),
                CreatePart("Ears", CyosField.Ears, options.Ears,
                    CreateColor("Skin", CyosField.EarSkinColor),
                    CreateColor("Colour 1", CyosField.EarsColor1), CreateColor("Colour 2", CyosField.EarsColor2), CreateColor("Colour 3", CyosField.EarsColor3)),
                CreatePart("Chest", CyosField.Chest, options.Chests,
                    CreateColor("Skin", CyosField.ChestSkinColor), CreateColor("Second skin colour", CyosField.ChestSecondSkinColor),
                    CreateColor("Colour 1", CyosField.ChestColor1), CreateColor("Colour 2", CyosField.ChestColor2), CreateColor("Colour 3", CyosField.ChestColor3)),
                CreatePart("Arms", CyosField.Arms, options.Arms,
                    CreateColor("Skin", CyosField.ArmsSkinColor), CreateColor("Second skin colour", CyosField.ArmsSecondSkinColor),
                    CreateColor("Colour 1", CyosField.ArmsColor1), CreateColor("Colour 2", CyosField.ArmsColor2), CreateColor("Colour 3", CyosField.ArmsColor3)),
                CreatePart("Legs", CyosField.Legs, options.Legs,
                    CreateColor("Skin", CyosField.LegsSkinColor), CreateColor("Second skin colour", CyosField.LegsSecondSkinColor),
                    CreateColor("Colour 1", CyosField.LegsColor1), CreateColor("Colour 2", CyosField.LegsColor2), CreateColor("Colour 3", CyosField.LegsColor3)),
                CreatePart("Tail", CyosField.Tail, options.Tails,
                    CreateColor("Skin", CyosField.TailSkinColor), CreateColor("Second skin colour", CyosField.TailSecondSkinColor)),
            ], () => _head.Choice ?? string.Empty) { IsOpen = true },
            new("Gear",
            [
                _weapon,
                CreatePart("Headgear", CyosField.Headgear, options.Headgear,
                    CreateColor("Colour 1", CyosField.HeadgearColor1), CreateColor("Colour 2", CyosField.HeadgearColor2), CreateColor("Colour 3", CyosField.HeadgearColor3)),
                CreatePart("Backpack", CyosField.Backpack, options.Backpacks,
                    CreateColor("Colour 1", CyosField.BackpackColor1), CreateColor("Colour 2", CyosField.BackpackColor2), CreateColor("Colour 3", CyosField.BackpackColor3)),
                CreatePart("Shoulder guards", CyosField.ShoulderGuards, options.ShoulderGuards,
                    CreateColor("Colour 1", CyosField.ShoulderGuardsColor1), CreateColor("Colour 2", CyosField.ShoulderGuardsColor2), CreateColor("Colour 3", CyosField.ShoulderGuardsColor3)),
                CreatePart("Arm guards", CyosField.ArmGuards, options.ArmGuards,
                    CreateColor("Colour 1", CyosField.ArmGuardsColor1), CreateColor("Colour 2", CyosField.ArmGuardsColor2), CreateColor("Colour 3", CyosField.ArmGuardsColor3)),
                CreatePart("Leg guards", CyosField.LegGuards, options.LegGuards,
                    CreateColor("Colour 1", CyosField.LegGuardsColor1), CreateColor("Colour 2", CyosField.LegGuardsColor2), CreateColor("Colour 3", CyosField.LegGuardsColor3)),
            ], () => _weapon.Choice ?? string.Empty),
            new("Powers", [_weaponPower, _elementalPower, _secretTechnique],
                () => string.Join(", ", _weaponPower.Choice, _elementalPower.Choice, _secretTechnique.Choice)),
            new("Voice and effects",
            [
                _catchphraseStart,
                _catchphraseEnd,
                CreatePart("Voice", CyosField.Voice, options.Voices),
                CreatePart("Voice effect", CyosField.VoiceEffect, options.VoiceEffects),
                CreatePart("Sound effects", CyosField.SoundEffects, options.SoundEffects),
                CreatePart("Music", CyosField.Music, options.Music),
                CreatePart("Aura", CyosField.Aura, options.Auras),
            ], () => $"“{_catchphraseStart.Choice} {_catchphraseEnd.Choice}”"),
            new("Body size",
            [
                CreateSize("Height", CyosField.Height),
                CreateSize("Muscles", CyosField.MuscleSize),
                CreateSize("Upper body", CyosField.UpperBodySize),
                CreateSize("Lower body", CyosField.LowerBodySize),
                CreateSize("Head", CyosField.HeadSize),
                CreateSize("Tail", CyosField.TailSize),
            ], () => $"Height {appearance[CyosField.Height]} of {CyosAppearance.MaxSize}"),
        ];
    }

    public IReadOnlyList<AppearanceGroupViewModel> Groups { get; }

    /// <summary>Whether no Imaginator was created yet.</summary>
    public bool IsEmpty => _appearance.BattleClass == 0;

    /// <summary>What stands out the most, as text.</summary>
    public string Summary => IsEmpty ? "No Imaginator yet" : $"{_head.Choice}, {_weapon.Choice}";

    /// <summary>Offers the weapons and powers of the battle class after it was changed.</summary>
    public void ShowBattleClass()
    {
        var options = _catalog.GetBattleClassOptions(_appearance.BattleClass);
        _weapon.Selector.Replace(options.Weapons);
        _weaponPower.Selector.Replace(options.WeaponPowers);
        _secretTechnique.Selector.Replace(options.SecretTechniques);
        OnPropertyChanged(nameof(IsEmpty));
        HandleChange();
    }

    /// <summary>Offers the powers of another element. As no power goes with two elements, the Imaginator gets the first one.</summary>
    public void ChangeElement(SkylanderElement? element)
    {
        var powers = _catalog.GetElementalPowers(element);
        if (powers.Count > 0 && powers.All(power => power.Id != _appearance[CyosField.ElementalPower]))
            _appearance[CyosField.ElementalPower] = powers[0].Id;
        _elementalPower.Selector.Replace(powers);
        HandleChange();
    }

    private AppearancePartViewModel CreatePart(string name, CyosField field, IReadOnlyList<FigureOption> options, params IReadOnlyList<AppearanceColorViewModel> colors)
        => new(name, CreateSelector(field, options), colors, hasPictures: field is not (CyosField.CatchphraseStart or CyosField.CatchphraseEnd));

    private AppearanceColorViewModel CreateColor(string name, CyosField field) => new(name, CreateSelector(field, _colors));

    private AppearanceSizeViewModel CreateSize(string name, CyosField field)
    {
        var size = new AppearanceSizeViewModel(name, _appearance, field);
        size.PropertyChanged += (_, _) => HandleChange();
        return size;
    }

    private OptionSelectorViewModel CreateSelector(CyosField field, IReadOnlyList<FigureOption> options)
    {
        return new OptionSelectorViewModel(options, () => _appearance[field], ChangeValue, NameUnknown);

        void ChangeValue(int value)
        {
            _appearance[field] = value;
            HandleChange();
        }

        string? NameUnknown(int value) => value == 0 || value == CyosAppearance.GetUnsetValue(field) ? NotSet : null;
    }

    private void HandleChange()
    {
        foreach (var group in Groups)
            group.RefreshSummary();
        OnPropertyChanged(nameof(Summary));
        Changed?.Invoke();
    }
}
