using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>The packed data of a self-made Imaginator: its parts, colours, powers and sounds.</summary>
public sealed class CyosAppearance
{
    /// <summary>The number of bytes that the packed data has.</summary>
    public const int ByteLength = 0x45;

    /// <summary>The highest value of the body sizes.</summary>
    public const int MaxSize = 8;

    /// <summary>Every field, in the order in which a figure stores them.</summary>
    public static IReadOnlyList<CyosField> Fields { get; } = Enum.GetValues<CyosField>();

    /// <summary>The value of each field, in the order of <see cref="Fields"/>.</summary>
    public int[] Values { get; private set; } = new int[Fields.Count];

    /// <summary>The value of a field.</summary>
    public int this[CyosField field]
    {
        get => Values[(int)field];
        set => Values[(int)field] = value;
    }

    /// <summary>The number of the battle class, which decides the weapons and most powers an Imaginator can have.</summary>
    public int BattleClass
    {
        get => this[CyosField.BattleClass];
        set => this[CyosField.BattleClass] = value;
    }

    /// <summary>Gets the number of bits that a field has.</summary>
    public static int GetBitCount(CyosField field) => field switch
    {
        >= CyosField.LowerBodySize and <= CyosField.TailSize => 4,
        CyosField.Aura or CyosField.Eyes => 6,
        >= CyosField.HeadSkinColor and <= CyosField.LegGuardsColor3 => 7,
        CyosField.Tail or CyosField.BattleClass or CyosField.VoiceEffect => 7,
        CyosField.SoundEffects or CyosField.CatchphraseStart or CyosField.CatchphraseEnd or CyosField.Music or CyosField.Voice => 8,
        CyosField.WeaponPower => 9,
        _ => 10,
    };

    /// <summary>Gets the value with which a field says that nothing was chosen, the highest one it can have.</summary>
    public static int GetUnsetValue(CyosField field) => (1 << GetBitCount(field)) - 1;

    /// <summary>Changes the battle class and, as only certain weapons and powers go with it, gives the Imaginator those that the
    /// game starts the class with.</summary>
    public void Apply(BattleClassEntry battleClass)
    {
        BattleClass = battleClass.Id;
        if (battleClass.Weapons.Count == 0)
            return;

        this[CyosField.Weapon] = battleClass.StartWeapon;
        this[CyosField.SecondaryWeapon] = battleClass.StartSecondaryWeapon ?? GetUnsetValue(CyosField.SecondaryWeapon);
        this[CyosField.WeaponPower] = battleClass.StartWeaponPower;
        this[CyosField.SecretTechnique] = battleClass.StartSecretTechnique;
    }

    /// <summary>Creates a deep copy of this appearance.</summary>
    public CyosAppearance Clone() => new() { Values = (int[])Values.Clone() };
}
