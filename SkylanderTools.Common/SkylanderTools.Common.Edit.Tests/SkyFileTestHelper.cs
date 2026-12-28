using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Edit.Tests;

/// Shared helpers for byte-level testing (no portal hardware exists in this repo).
internal static class SkyFileTestHelper
{
    // Unlikely to exist in the embedded catalog, so the serializer falls back to a Skylander.
    private const ushort UnknownCharacterId = 60000;

    private const int SequenceOffset = 0x09;
    private const int ExtensionOffset = 0x70;
    private const int ExtensionLength = 0x40;
    private const int ExtensionSequenceOffset = 0x72;

    // Real catalog ids of other kinds of figures (Jet Stream / Biter's Bane / Magic Creation Crystal).
    internal const ushort VehicleCharacterId = 3220;
    internal const ushort TrapCharacterId = 210;
    internal const ushort CreationCrystalCharacterId = 680;

    internal static ISkylanderRepository CreateRepository() => new SkylanderRepository();

    internal static ISkyFileSerializer CreateSerializer() => new SkyFileSerializer(CreateRepository());

    internal static SkylanderFile CreateBlankSkylanderFile(ISkyFileSerializer serializer, ushort variant = 0)
        => (SkylanderFile)CreateBlankFile(serializer, UnknownCharacterId, variant);

    internal static SkylanderFile CreateBlankSkylanderFile(ISkyFileSerializer serializer, SkyObjectEntry entry)
        => (SkylanderFile)CreateBlankFile(serializer, (ushort)entry.Id!, (ushort)entry.VariantNumber!);

    internal static VehicleFile CreateBlankVehicleFile(ISkyFileSerializer serializer)
        => (VehicleFile)CreateBlankFile(serializer, VehicleCharacterId);

    internal static TrapFile CreateBlankTrapFile(ISkyFileSerializer serializer)
        => (TrapFile)CreateBlankFile(serializer, TrapCharacterId);

    internal static CreationCrystalFile CreateBlankCreationCrystalFile(ISkyFileSerializer serializer)
        => (CreationCrystalFile)CreateBlankFile(serializer, CreationCrystalCharacterId);

    private static SkyFile CreateBlankFile(ISkyFileSerializer serializer, ushort characterId, ushort variant = 0)
        => serializer.Deserialize(SkyFileHeader.BuildBlankDump(characterId, variant));

    internal static TFile RoundTrip<TFile>(ISkyFileSerializer serializer, TFile file) where TFile : SkyFile
        => (TFile)serializer.Deserialize(serializer.Serialize(file));

    /// Decrypts a dump the way the serializer does, so tests can look at the stored bytes.
    internal static byte[] Decrypt(byte[] dump)
    {
        var decrypted = (byte[])dump.Clone();
        SkyFileCrypto.Decrypt(decrypted, BlankBlocks.Find(dump));
        return decrypted;
    }

    /// The first save area of a decrypted dump, addressed by the offsets of the format notes.
    internal static SaveArea FirstArea(byte[] decrypted) => SaveArea.First(decrypted);

    /// The save data of a figure as a game reads it: the copy of each region that was written last.
    internal static SaveArea LatestArea(byte[] dump)
    {
        var decrypted = Decrypt(dump);
        var (first, second) = (SaveArea.First(decrypted), SaveArea.Second(decrypted));
        if (second[SequenceOffset] > first[SequenceOffset])
            first.WriteBytes(0, second.ReadBytes(0, ExtensionOffset));
        if (second[ExtensionSequenceOffset] > first[ExtensionSequenceOffset])
            first.WriteBytes(ExtensionOffset, second.ReadBytes(ExtensionOffset, ExtensionLength));
        return first;
    }

    /// Serializes the file, changes its decrypted bytes in a way the app itself never would (e.g. leftovers
    /// of a real game), and encrypts it again.
    internal static byte[] SerializeThenMutate(ISkyFileSerializer serializer, SkyFile file, Action<SaveArea> mutate)
    {
        var dump = serializer.Serialize(file);
        var decrypted = Decrypt(dump);
        mutate(FirstArea(decrypted));
        return Encrypt(decrypted, dump);
    }

    /// Encrypts a changed dump, leaving the blocks blank that were blank in the original.
    internal static byte[] Encrypt(byte[] decrypted, byte[] originalDump)
    {
        var encrypted = (byte[])decrypted.Clone();
        SkyFileCrypto.Encrypt(encrypted, BlankBlocks.Find(originalDump));
        return encrypted;
    }

    /// Encrypts a dump in which only the given part of one save area was ever written.
    internal static byte[] EncryptArea(byte[] decrypted, SaveArea area, int length)
    {
        var blankBlocks = new BlankBlocks(ulong.MaxValue);
        for (var offset = 0; offset < length; offset += MifareBlocks.Size)
            blankBlocks = blankBlocks.With(area.BlockAt(offset), isBlank: false);

        var encrypted = (byte[])decrypted.Clone();
        SkyFileCrypto.Encrypt(encrypted, blankBlocks);
        return encrypted;
    }

    /// Recalculates every checksum, as a game does when it saves.
    internal static void UpdateChecksums(SaveArea area, SaveLayout layout)
    {
        if (layout.HasExtension)
            area.WriteUInt16(0x70, Crc16.Compute([0x06, 0x01, .. area.ReadBytes(0x72, 0x3E)]));
        area.WriteUInt16(0x0A, Crc16.Compute([.. area.ReadBytes(0x40, layout.ContentLength), .. new byte[layout.ContentPadding]]));
        area.WriteUInt16(0x0C, Crc16.Compute(area.ReadBytes(0x10, 0x30)));
        area.WriteUInt16(0x0E, Crc16.Compute([.. area.ReadBytes(0, 0x0E), 0x05, 0x00]));
    }
}
