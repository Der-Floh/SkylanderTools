using System.Text;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Converts the save data of Creation Crystals and other Imaginators.</summary>
internal sealed class CreationCrystalCodec()
    : FigureCodec<CreationCrystalFile>(SaveLayout.CreationCrystal, data => new CreationCrystalFile(data))
{
    private const int ExperienceOffset = 0x00;
    private const int MoneyOffset = 0x03;
    private const int ElementOffset = 0x19;
    private const int AppearanceOffset = 0x7C;

    // The names of all other figures have two bytes per character.
    private static readonly Encoding NicknameEncoding = Encoding.GetEncoding("iso-8859-1");

    protected override void Read(SaveData save, CreationCrystalFile file)
    {
        var main = save.Main;
        file.Experience = main.ReadUInt24(ExperienceOffset);
        file.Money = main.ReadUInt16(MoneyOffset);
        file.CumulativeSeconds = main.ReadUInt32(TimeOnPortalOffset);
        file.Element = main[ElementOffset];
        file.Nickname = main.ReadText(NicknameOffset, CreationCrystalFile.MaxNicknameLength, NicknameEncoding);
        file.LastPlaced = main.ReadTimestamp(LastPlacedOffset);
        file.LastReset = main.ReadTimestamp(LastResetOffset);

        var reader = new SkyBitReader(main.ReadBytes(AppearanceOffset, CyosAppearance.ByteLength));
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
            file.Appearance.Values[i] = reader.Read(CyosAppearance.Schema[i].Bits);
    }

    protected override void Write(CreationCrystalFile file, SaveData save)
    {
        var main = save.Main;
        main.WriteUInt24(ExperienceOffset, file.Experience);
        main.WriteUInt16(MoneyOffset, file.Money);
        main.WriteUInt32(TimeOnPortalOffset, file.CumulativeSeconds);
        main[ElementOffset] = file.Element;
        main.WriteText(NicknameOffset, CreationCrystalFile.MaxNicknameLength, NicknameEncoding, file.Nickname);
        main.WriteTimestamp(LastPlacedOffset, file.LastPlaced);
        main.WriteTimestamp(LastResetOffset, file.LastReset);

        var appearance = main.ReadBytes(AppearanceOffset, CyosAppearance.ByteLength);
        var writer = new SkyBitWriter(appearance);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
            writer.Write(file.Appearance.Values[i], CyosAppearance.Schema[i].Bits);
        main.WriteBytes(AppearanceOffset, appearance);
    }
}
