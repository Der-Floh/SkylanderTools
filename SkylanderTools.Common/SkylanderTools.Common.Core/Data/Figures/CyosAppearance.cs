namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>One field in the CYOS (Imaginators) appearance struct: its name and bit width.</summary>
/// <param name="name">The human-readable field name.</param>
/// <param name="bits">The number of bits the field occupies in the packed stream.</param>
public readonly struct CyosField(string name, int bits)
{
    /// <summary>The human-readable field name.</summary>
    public string Name { get; } = name;

    /// <summary>The number of bits the field occupies in the packed stream.</summary>
    public int Bits { get; } = bits;
}

/// <summary>The bit-packed appearance data of a Creation Crystal Imaginator (weapons, body parts, colors,
/// battle class, sound, and power flags), stored as one value per <see cref="Schema"/> field.</summary>
/// <remarks>
/// The exact field semantics come from the community format notes, which flag this struct as still being
/// worked out - so treat individual field meanings as provisional. The bit widths and ordering are what
/// make a load/save round-trip byte-exact, and those are pinned by <see cref="Schema"/>.
/// </remarks>
public sealed class CyosAppearance
{
    /// <summary>The name of the field that holds the battle class.</summary>
    public const string BattleClassField = "Battle Class";

    /// <summary>The ordered field layout of the packed appearance stream.</summary>
    public static IReadOnlyList<CyosField> Schema { get; } =
    [
        new("Primary Weapon", 10),
        new("Secondary Weapon", 10),
        new("Backpack", 10),
        new("Headgear", 10),
        new("Leg Guards", 10),
        new("Arm Guards", 10),
        new("Shoulder Guards", 10),
        new("Ears", 10),
        new("Lower Body Scale", 4),
        new("Upper Body Scale", 4),
        new("Height", 4),
        new("Muscle Scale", 4),
        new("Head Scale", 4),
        new("Tail Width", 4),
        new("Head", 10),
        new("Torso", 10),
        new("Arms", 10),
        new("Legs/Tasset", 10),
        new("Tail", 7),
        new("Head Color 1", 7),
        new("Head Color 2", 7),
        new("Head Color 3", 7),
        new("Head Color 4", 7),
        new("Head Color 5", 7),
        new("Ear Color", 7),
        new("Arms Color 1", 7),
        new("Arms Color 2", 7),
        new("Arms Color 3", 7),
        new("Arms Color 4", 7),
        new("Arms Color 5", 7),
        new("Torso Color 1", 7),
        new("Torso Color 2", 7),
        new("Torso Color 3", 7),
        new("Torso Color 4", 7),
        new("Torso Color 5", 7),
        new("Legs Color 1", 7),
        new("Legs Color 2", 7),
        new("Legs Color 3", 7),
        new("Legs Color 4", 7),
        new("Legs Color 5", 7),
        new("Eye Color 1", 7),
        new("Eye Color 2", 7),
        new("Tail Color 1", 7),
        new("Tail Color 2", 7),
        new("Ears Color 1", 7),
        new("Ears Color 2", 7),
        new("Ears Color 3", 7),
        new("Headgear Color 1", 7),
        new("Headgear Color 2", 7),
        new("Headgear Color 3", 7),
        new("Arm Guards Color 1", 7),
        new("Arm Guards Color 2", 7),
        new("Arm Guards Color 3", 7),
        new("Shoulder Guards Color 1", 7),
        new("Shoulder Guards Color 2", 7),
        new("Shoulder Guards Color 3", 7),
        new("Backpack Color 1", 7),
        new("Backpack Color 2", 7),
        new("Backpack Color 3", 7),
        new("Leg Guards Color 1", 7),
        new("Leg Guards Color 2", 7),
        new("Leg Guards Color 3", 7),
        new("Second Power Flags", 10),
        new("Tertiary Power Flags", 10),
        new(BattleClassField, 7),
        new("Aura", 6),
        new("Sound Effects", 8),
        new("Eyes", 6),
        new("Catchphrase 1", 8),
        new("Catchphrase 2", 8),
        new("Music", 8),
        new("Voice", 8),
        new("Voice Filter", 7),
        new("Primary Power Flags", 9),
    ];

    /// <summary>The total number of bytes the packed appearance stream occupies.</summary>
    public const int ByteLength = 0x45;

    /// <summary>The value of each <see cref="Schema"/> field, in the same order.</summary>
    public int[] Values { get; private set; } = new int[Schema.Count];

    /// <summary>Gets or sets a field's value by its <see cref="Schema"/> name.</summary>
    public int this[string fieldName]
    {
        get => Values[IndexOf(fieldName)];
        set => Values[IndexOf(fieldName)] = value;
    }

    /// <summary>The battle class id, used to interpret several other fields (see the format notes).</summary>
    public int BattleClass
    {
        get => this[BattleClassField];
        set => this[BattleClassField] = value;
    }

    /// <summary>Creates a deep copy of this appearance.</summary>
    public CyosAppearance Clone() => new() { Values = (int[])Values.Clone() };

    private static int IndexOf(string fieldName)
    {
        for (var i = 0; i < Schema.Count; i++)
        {
            if (Schema[i].Name == fieldName)
                return i;
        }
        throw new ArgumentOutOfRangeException(nameof(fieldName), fieldName, "Unknown CYOS field.");
    }
}
