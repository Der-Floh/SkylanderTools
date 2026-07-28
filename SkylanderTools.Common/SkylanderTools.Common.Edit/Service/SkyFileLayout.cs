using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Crypto;

namespace SkylanderTools.Common.Edit.Service;

/// <summary>Byte-offset constants and section-resolution helpers for the `.sky` NFC file layout.</summary>
/// <remarks>
/// The NFC format stores two redundant, independently-selected stat sections ("banks"). SectionA/B
/// hold money/XP/nickname/etc.; SectionAType4/B hold heroic-challenge/quest data. Whichever half
/// has the higher version byte is the active copy - see <see cref="ResolveSectionBase"/>/
/// <see cref="ResolveType4Base"/>.
/// </remarks>
internal static class SkyFileLayout
{
    /// <summary>Byte offset of the block-0 identity word (the tag UID's lead bytes on real hardware; a
    /// fixed <c>(characterId | variant) + 1</c> marker on emulator-created figures - without it a game
    /// will not recognise the figure).</summary>
    public const int IdentityOffset = 0x00;

    /// <summary>Byte offset of the character id field.</summary>
    public const int CharacterIdOffset = 0x10;

    /// <summary>Byte offset of the variant id field.</summary>
    public const int VariantOffset = 0x1C;

    /// <summary>Byte offset of the header CRC field.</summary>
    public const int HeaderCrcOffset = 0x1E;

    /// <summary>Byte offset of the file-level permissions field.</summary>
    public const int PermissionsOffset = 0x36;

    /// <summary>The fixed value written to the file-level permissions field.</summary>
    public const uint PermissionsValue = 0x690F0F0F;

    /// <summary>The fixed value written to each block's permissions field.</summary>
    public const uint BlockPermissionsValue = 0x69080F7F;

    /// <summary>The size, in bytes, of one NFC block.</summary>
    public const int BlockSize = 64;

    /// <summary>Byte offset, within a block, of that block's permissions field.</summary>
    public const int BlockPermissionsOffset = 54;

    /// <summary>The number of NFC blocks in a file.</summary>
    public const int BlockCount = 16;

    /// <summary>Byte offset of stat section A.</summary>
    public const int SectionABase = 128;

    /// <summary>Byte offset of stat section B.</summary>
    public const int SectionBBase = 576;

    /// <summary>Byte offset of section A's version byte.</summary>
    public const int SectionAVersionByte = 137;

    /// <summary>Byte offset of section B's version byte.</summary>
    public const int SectionBVersionByte = 585;

    /// <summary>Byte offset of section A's type-4 (heroic-challenge/quest) block.</summary>
    public const int SectionAType4Base = 274;

    /// <summary>Byte offset of section B's type-4 (heroic-challenge/quest) block.</summary>
    public const int SectionBType4Base = 722;

    // Field offsets relative to the active stat section base (see ResolveSectionBase). Experience byte A
    // occupies the three bytes at the section base itself.
    public const int GoldOffset = 3;
    public const int TimeOnPortalOffset = 5;
    public const int SkillPathOffset = 16;
    public const int UpgradesHighOffset = 17;
    public const int PlatformFlags2011Offset = 0x13;
    public const int HatSlotAOffset = 20;
    public const int RegionCountIdOffset = 0x16;
    public const int PlatformFlags2013Offset = 0x17;
    public const int OwnerIdOffset = 0x18;
    public const int LastPlayedOffset = 0x50;
    public const int HeroicChallengesLowOffset = 0x56;
    public const int HeroPointsOffset = 0x5A;
    public const int FirstPlayedOffset = 0x60;

    // Vehicle-only field offsets relative to the active stat section base. Experience is a self-contained
    // 24-bit value at the section base; cumulative time and both timestamps reuse the shared offsets above.
    public const int VehicleFlagsOffset = 0x10;
    public const int VehicleDecorationOffset = 0x18;
    public const int VehicleTopperOffset = 0x19;
    public const int VehicleNeonOffset = 0x1A;
    public const int VehicleShoutOffset = 0x1B;
    public const int VehicleModFlagsOffset = 0x4E;

    // Field offsets relative to the active type-4 block base (see ResolveType4Base). ExperienceCOffset
    // and GearbitsOffset are the same physical byte reused per figure type.
    public const int ExperienceBOffset = 1;
    public const int ExperienceCOffset = 6;
    public const int GearbitsOffset = 6;
    public const int ExperienceOverflowOffset = 8;
    public const int Flags2Offset = 0x04;
    public const int HatSlotBOffset = 3;
    public const int HatSlotCOffset = 10;
    public const int TrinketOffset = 0x0B;
    public const int HatSlotDOffset = 12;
    public const int BattlegroundsOffset = 0x0E;
    public const int HeroicChallengesMidOffset = 0x12;
    public const int HeroicChallengesHighOffset = 0x13;
    public const int HeroicChallengesTopOffset = 0x14;
    public const int QuestByteAOffset = 0x15;
    public const int QuestByteBOffset = 0x16;
    public const int QuestByteCOffset = 0x17;
    public const int QuestByteDOffset = 0x18;
    public const int QuestByteEOffset = 0x19;
    public const int BadguyBasherLowOffset = 0x35;
    public const int BadguyBasherHighOffset = 0x36;

    // Trap "struct offsets" - positions within the trailer-excluded trap data structure, resolved to
    // physical byte offsets via StructToPhysical. Villain sub-fields are relative to a villain's base.
    public const int TrapPreTrappedStructOffset = 0x00;
    public const int TrapUniqueCountStructOffset = 0x01;
    public const int TrapVariantVillainStructOffset = 0x07;
    public const int TrapActiveVillainStructOffset = 0x10;
    public const int TrapFirstCachedVillainStructOffset = 0x40;
    public const int TrapCachedVillainStride = 0x30;
    public const int VillainIdStructOffset = 0x00;
    public const int VillainEvolvedStructOffset = 0x01;
    public const int VillainHatStructOffset = 0x02;
    public const int VillainTrinketStructOffset = 0x03;
    public const int VillainNicknameStructOffset = 0x04;
    public const int VillainNicknameByteLength = 32;

    // CYOS (Creation Crystal / Imaginators) struct offsets. Money/time/timestamps reuse the shared offsets.
    public const int CyosElementStructOffset = 0x19;
    public const int CyosNicknameStructOffset = 0x20;
    public const int CyosNicknameByteLength = 32;
    public const int CyosDataStructOffset = 0x7C;

    // One "struct group" is 3 data blocks (0x30 bytes) followed by a 16-byte trailer, so 0x30 bytes of
    // struct data occupy 0x40 physical bytes.
    private const int StructGroupDataBytes = 0x30;
    private const int StructGroupPhysicalBytes = 0x40;

    /// <summary>Maps a trailer-excluded struct offset to its physical byte offset from the section base,
    /// skipping the Mifare sector trailers that interrupt the data every fourth block.</summary>
    public static int StructToPhysical(int sectionBase, int structOffset)
        => sectionBase + (structOffset / StructGroupDataBytes) * StructGroupPhysicalBytes + (structOffset % StructGroupDataBytes);

    // A hat id is stored in one of four slots picked by id range; slot D stores its id biased down.
    public const int HatSlotBThreshold = 46;
    public const int HatSlotCThreshold = 97;
    public const int HatSlotDThreshold = 256;
    public const int HatSlotDBias = 256;

    /// <summary>The value written to the region-count-id byte: post-SSA games use two data regions,
    /// encoded as <c>(1 &lt;&lt; (dataRegionCount - 1)) - 1</c>. Harmless for Spyro's Adventure, which ignores it.</summary>
    public const byte RegionCountIdValue = 1;

    /// <summary>The number of bytes in a played-timestamp field (minute, hour, day, month, 2-byte year).</summary>
    public const int PlayedTimestampByteLength = 6;

    /// <summary>Builds a brand-new, uninitialised figure dump: identity word, character id, variant,
    /// permissions and header checksum only, with both save areas left blank and unencrypted. A game
    /// initialises the save area itself when the figure is first placed - this matches how a factory-fresh
    /// physical figure (and RPCS3's own figure-creation) is laid out. Writing an already-active save area
    /// instead makes games reject the figure.</summary>
    /// <param name="characterId">The figure's character id.</param>
    /// <param name="variant">The figure's variant id.</param>
    public static byte[] BuildBlankDump(ushort characterId, ushort variant)
    {
        var data = new byte[SkyFile.FileSize];
        WriteIdentity(data, characterId, variant);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(CharacterIdOffset), characterId);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(VariantOffset), variant);
        WritePermissions(data);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(HeaderCrcOffset), SkyFileCrc.ComputeHeader(data));
        return data;
    }

    /// <summary>Writes the block-0 identity word that games require to recognise an emulator-created figure.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <param name="characterId">The figure's character id.</param>
    /// <param name="variant">The figure's variant id.</param>
    public static void WriteIdentity(byte[] data, ushort characterId, ushort variant)
        => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(IdentityOffset), (ushort)((characterId | variant) + 1));

    /// <summary>Writes the fixed file- and block-level permissions bytes.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    public static void WritePermissions(byte[] data)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(PermissionsOffset), PermissionsValue);
        for (var block = 1; block < BlockCount; block++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan((block * BlockSize) + BlockPermissionsOffset), BlockPermissionsValue);
        }
    }

    /// <summary>Resolves which stat section (A or B) is currently active.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <returns><see cref="SectionABase"/> or <see cref="SectionBBase"/>.</returns>
    public static int ResolveSectionBase(byte[] data)
        => IsNewerSequence(data[SectionAVersionByte], data[SectionBVersionByte]) ? SectionABase : SectionBBase;

    /// <summary>Resolves which type-4 block (A or B) is currently active.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    /// <returns><see cref="SectionAType4Base"/> or <see cref="SectionBType4Base"/>.</returns>
    public static int ResolveType4Base(byte[] data)
        => IsNewerSequence(data[SectionAType4Base], data[SectionBType4Base]) ? SectionAType4Base : SectionBType4Base;

    /// <summary>Whether area-sequence value <paramref name="a"/> is the newer (more recently written) of the
    /// two, using the format's modular-successor rule: the newer area's sequence is one greater than the
    /// other, wrapping through 0 (so 0 is newer than 255). Ties (e.g. a blank figure's two 0s) resolve to A.</summary>
    public static bool IsNewerSequence(byte a, byte b)
        => a == b || (byte)(a - b) < 0x80;

    /// <summary>Detects whether a file has real NFC stat data or is still in its plain/blank form.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    public static SkyFileFormat DetectFormat(byte[] data)
        => data[SectionAVersionByte] != 0 || data[SectionBVersionByte] != 0
            ? SkyFileFormat.NFC
            : SkyFileFormat.Plain;
}
