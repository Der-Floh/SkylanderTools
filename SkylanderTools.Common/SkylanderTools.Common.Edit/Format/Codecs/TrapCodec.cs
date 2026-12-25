using System.Text;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Converts the save data of traps.</summary>
internal sealed class TrapCodec() : FigureCodec<TrapFile>(SaveLayout.Trap, data => new TrapFile(data))
{
    private const int PreTrappedOffset = 0x00;
    private const int UniqueVillainsOffset = 0x01;
    private const int VariantVillainOffset = 0x07;
    private const int ActiveVillainOffset = 0x10;
    private const int FirstCachedVillainOffset = 0x40;
    private const int CachedVillainLength = 0x30;

    private const int VillainIdOffset = 0x00;
    private const int VillainEvolvedOffset = 0x01;
    private const int VillainHatOffset = 0x02;
    private const int VillainTrinketOffset = 0x03;
    private const int VillainNicknameOffset = 0x04;
    private const int VillainNicknameLength = TrappedVillain.MaxNicknameLength * sizeof(char);

    protected override void Read(SaveData save, TrapFile file)
    {
        file.UniqueVillainsCaptured = save.Main[UniqueVillainsOffset];
        file.VariantVillainId = save.Main[VariantVillainOffset];

        ReadVillain(save.Main, ActiveVillainOffset, file.ActiveVillain);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            ReadVillain(save.Main, CachedVillainOffset(i), file.CachedVillains[i]);
    }

    protected override void Write(TrapFile file, SaveData save)
    {
        var main = save.Main;
        main[UniqueVillainsOffset] = file.UniqueVillainsCaptured;
        if (main[VariantVillainOffset] != file.VariantVillainId)
        {
            main[VariantVillainOffset] = file.VariantVillainId;
            main[PreTrappedOffset] = ToByte(file.HasPreTrappedVillain);
        }

        WriteVillain(file.ActiveVillain, main, ActiveVillainOffset);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            WriteVillain(file.CachedVillains[i], main, CachedVillainOffset(i));
    }

    private static int CachedVillainOffset(int index) => FirstCachedVillainOffset + (index * CachedVillainLength);

    private static void ReadVillain(SaveArea area, int offset, TrappedVillain villain)
    {
        villain.VillainId = area[offset + VillainIdOffset];
        villain.Evolved = IsEvolved(area, offset);
        villain.Hat = area[offset + VillainHatOffset];
        villain.Trinket = area[offset + VillainTrinketOffset];
        villain.Nickname = area.ReadText(offset + VillainNicknameOffset, VillainNicknameLength, Encoding.Unicode);
    }

    private static void WriteVillain(TrappedVillain villain, SaveArea area, int offset)
    {
        area[offset + VillainIdOffset] = villain.VillainId;
        if (IsEvolved(area, offset) != villain.Evolved)
            area[offset + VillainEvolvedOffset] = ToByte(villain.Evolved);
        area[offset + VillainHatOffset] = villain.Hat;
        area[offset + VillainTrinketOffset] = villain.Trinket;
        area.WriteText(offset + VillainNicknameOffset, VillainNicknameLength, Encoding.Unicode, villain.Nickname);
    }

    private static bool IsEvolved(SaveArea area, int offset) => area[offset + VillainEvolvedOffset] != 0;

    private static byte ToByte(bool value) => (byte)(value ? 1 : 0);
}
