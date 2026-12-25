using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Finds the codec for a kind of figure.</summary>
internal static class FigureCodecs
{
    private static readonly SkylanderCodec Skylander = new();
    private static readonly VehicleCodec Vehicle = new();
    private static readonly TrapCodec Trap = new();
    private static readonly CreationCrystalCodec CreationCrystal = new();
    private static readonly ItemCodec Item = new();

    /// <summary>The codec for catalog entries of <paramref name="type"/>.</summary>
    public static IFigureCodec For(SkyObjectType type) => type switch
    {
        SkyObjectType.Skylander => Skylander,
        SkyObjectType.Vehicle => Vehicle,
        SkyObjectType.Trap => Trap,
        SkyObjectType.CreationCrystal => CreationCrystal,
        SkyObjectType.Item => Item,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No codec exists for this type of figure."),
    };

    /// <summary>The codec that created <paramref name="file"/>.</summary>
    public static IFigureCodec For(SkyFile file) => file switch
    {
        SkylanderFile => Skylander,
        VehicleFile => Vehicle,
        TrapFile => Trap,
        CreationCrystalFile => CreationCrystal,
        _ => Item,
    };
}
