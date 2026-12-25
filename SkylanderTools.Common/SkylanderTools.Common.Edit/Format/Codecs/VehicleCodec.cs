using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Converts the save data of SuperChargers vehicles.</summary>
internal sealed class VehicleCodec() : FigureCodec<VehicleFile>(SaveLayout.Figure, data => new VehicleFile(data))
{
    private const int ExperienceOffset = 0x00;
    private const int FlagsOffset = 0x10;
    private const int DecorationOffset = 0x18;
    private const int TopperOffset = 0x19;
    private const int NeonOffset = 0x1A;
    private const int ShoutOffset = 0x1B;
    private const int ModFlagsOffset = 0x3E;
    private const int GearbitsOffset = 0x78;

    protected override void Read(SaveData save, VehicleFile file)
    {
        var main = save.Main;
        file.Experience = main.ReadUInt24(ExperienceOffset);
        file.CumulativeSeconds = main.ReadUInt32(TimeOnPortalOffset);
        file.VehicleFlags = main.ReadUInt24(FlagsOffset);
        file.PlatformFlags2011 = main[PlatformFlags2011Offset];
        file.PlatformFlags2013 = main[PlatformFlags2013Offset];
        file.Decoration = main[DecorationOffset];
        file.Topper = main[TopperOffset];
        file.Neon = main[NeonOffset];
        file.Shout = main[ShoutOffset];
        file.ModFlags = main.ReadUInt16(ModFlagsOffset);
        file.LastPlaced = main.ReadTimestamp(LastPlacedOffset);
        file.LastReset = main.ReadTimestamp(LastResetOffset);
        file.Gearbits = save.Extension.ReadUInt16(GearbitsOffset);
    }

    protected override void Write(VehicleFile file, SaveData save)
    {
        var main = save.Main;
        main.WriteUInt24(ExperienceOffset, file.Experience);
        main.WriteUInt32(TimeOnPortalOffset, file.CumulativeSeconds);
        main.WriteUInt24(FlagsOffset, file.VehicleFlags);
        main[PlatformFlags2011Offset] = file.PlatformFlags2011;
        main[PlatformFlags2013Offset] = file.PlatformFlags2013;
        main[DecorationOffset] = file.Decoration;
        main[TopperOffset] = file.Topper;
        main[NeonOffset] = file.Neon;
        main[ShoutOffset] = file.Shout;
        main.WriteUInt16(ModFlagsOffset, file.ModFlags);
        main.WriteTimestamp(LastPlacedOffset, file.LastPlaced);
        main.WriteTimestamp(LastResetOffset, file.LastReset);
        save.Extension.WriteUInt16(GearbitsOffset, file.Gearbits);
    }
}
