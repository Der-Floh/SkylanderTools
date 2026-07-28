using System.Buffers.Binary;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Service;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Edit.Tests;

/// Shared round-trip helpers for byte-array-level testing (no portal hardware exists in this repo).
internal static class SkyFileTestHelper
{
    // Mirrors SkyFileSerializer.cs's private constants - these tests pin the byte format, not its internals.
    internal const int SectionABase = 128;
    internal const int SectionAVersionByte = 137;
    internal const int SectionBVersionByte = 585;
    internal const int SectionAType4Base = 274;

    // Hat slot offsets, matching ReadHat/WriteHat in SkyFileSerializer.cs.
    internal const int HatSlotSsaOffset = SectionABase + 20;
    internal const int HatSlotSgOffset = SectionAType4Base + 3;
    internal const int HatSlotSfOffset = SectionAType4Base + 10;
    internal const int HatSlotScOffset = SectionAType4Base + 12;

    // HeroicChallenges' high-bits byte, matching WriteHeroicChallenges/ReadHeroicChallenges.
    internal const int HeroicChallengesHighByteOffset = SectionAType4Base + 0x14;

    // Flags2's low byte (upgrade high bits + accolades), matching Read/WriteExtendedStats.
    internal const int Flags2LowByteOffset = SectionAType4Base + 0x04;

    // Quest block bytes, matching ReadQuests/WriteQuests.
    internal const int QuestByteCOffset = SectionAType4Base + 0x17;
    internal const int QuestByteEOffset = SectionAType4Base + 0x19;

    // Nickname's two 16-byte halves, matching ReadNickname/WriteNickname - not contiguous, since
    // sectionBase+0x30..+0x3F is the sector's (unwritable) trailer block.
    internal const int NicknameFirstHalfOffset = SectionABase + 0x20;
    internal const int NicknameSecondHalfOffset = SectionABase + 0x40;

    // Unlikely to exist in the embedded catalog, so ResolveType falls back to Skylander.
    private const ushort TestCharacterId = 60000;

    // Real catalog ids whose type resolves correctly through the repository (Jet Stream / Biter's Bane /
    // Magic Creation Crystal).
    internal const ushort VehicleCharacterId = 3220;
    internal const ushort TrapCharacterId = 210;
    internal const ushort CreationCrystalCharacterId = 680;

    internal static ISkylanderRepository CreateRepository() => new SkylanderRepository();

    internal static ISkyFileSerializer CreateSerializer() => new SkyFileSerializer(CreateRepository());

    internal static SkylanderFile CreateBlankSkylanderFile(ISkyFileSerializer serializer)
        => (SkylanderFile)CreateBlankFile(serializer, TestCharacterId);

    internal static VehicleFile CreateBlankVehicleFile(ISkyFileSerializer serializer)
        => (VehicleFile)CreateBlankFile(serializer, VehicleCharacterId);

    internal static TrapFile CreateBlankTrapFile(ISkyFileSerializer serializer)
        => (TrapFile)CreateBlankFile(serializer, TrapCharacterId);

    internal static CreationCrystalFile CreateBlankCreationCrystalFile(ISkyFileSerializer serializer)
        => (CreationCrystalFile)CreateBlankFile(serializer, CreationCrystalCharacterId);

    private static SkyFile CreateBlankFile(ISkyFileSerializer serializer, ushort characterId)
    {
        var raw = new byte[SkyFile.FileSize];
        BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset), characterId);
        return serializer.Deserialize(raw);
    }

    internal static SkylanderFile RoundTrip(ISkyFileSerializer serializer, SkylanderFile file)
        => (SkylanderFile)RoundTripFile(serializer, file);

    internal static SkyFile RoundTripFile(ISkyFileSerializer serializer, SkyFile file)
    {
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        return serializer.Deserialize(serialized);
    }

    /// Serializes the file, then decrypts, applies a raw-byte mutation to the plaintext that the
    /// normal Write* methods can't produce (e.g. simulating stale multi-slot data from a real
    /// game write), re-encrypts, and returns the mutated bytes ready for Deserialize.
    internal static byte[] SerializeThenMutatePlaintext(ISkyFileSerializer serializer, SkylanderFile file, Action<byte[]> mutate)
    {
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        SkyFileCrypto.Decrypt(serialized);
        mutate(serialized);
        SkyFileCrypto.Encrypt(serialized);
        return serialized;
    }
}
