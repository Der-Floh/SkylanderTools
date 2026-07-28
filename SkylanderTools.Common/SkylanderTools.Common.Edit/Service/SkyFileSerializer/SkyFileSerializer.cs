using System.Buffers.Binary;
using System.Text;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Extensions;

namespace SkylanderTools.Common.Edit.Service.SkyFileSerializer;

/// <inheritdoc/>
/// <summary>Creates a serializer backed by the given catalog.</summary>
/// <param name="repository">The catalog used to attach entry/group data and resolve object types.</param>
public sealed class SkyFileSerializer(ISkylanderRepository repository) : ISkyFileSerializer
{

    /// <inheritdoc/>
    public SkyFile Deserialize(byte[] data)
    {
        if (data.Length != SkyFile.FileSize)
            throw new ArgumentException($"Sky file must be exactly {SkyFile.FileSize} bytes.", nameof(data));

        var raw = (byte[])data.Clone();
        var format = SkyFileLayout.DetectFormat(raw);
        if (format == SkyFileFormat.NFC)
            SkyFileCrypto.Decrypt(raw);

        var characterId = BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(SkyFileLayout.CharacterIdOffset));
        var variant = BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(SkyFileLayout.VariantOffset));

        switch (ResolveType(characterId))
        {
            case SkyObjectType.Skylander:
                {
                    var file = new SkylanderFile(raw) { CharacterId = characterId, Variant = variant };
                    if (format == SkyFileFormat.NFC)
                        ReadNfcStats(raw, file);
                    SkyFileDatabaseInfo.Attach(file, repository);
                    return file;
                }
            case SkyObjectType.Vehicle:
                {
                    var file = new VehicleFile(raw) { CharacterId = characterId, Variant = variant };
                    if (format == SkyFileFormat.NFC)
                        ReadVehicleStats(raw, file);
                    SkyFileDatabaseInfo.Attach(file, repository);
                    return file;
                }
            case SkyObjectType.Trap:
                {
                    var file = new TrapFile(raw) { CharacterId = characterId, Variant = variant };
                    if (format == SkyFileFormat.NFC)
                        ReadTrapStats(raw, file);
                    SkyFileDatabaseInfo.Attach(file, repository);
                    return file;
                }
            case SkyObjectType.CreationCrystal:
                {
                    var file = new CreationCrystalFile(raw) { CharacterId = characterId, Variant = variant };
                    if (format == SkyFileFormat.NFC)
                        ReadCyosStats(raw, file);
                    SkyFileDatabaseInfo.Attach(file, repository);
                    return file;
                }
            default:
                {
                    var file = new ItemFile(raw) { CharacterId = characterId, Variant = variant };
                    SkyFileDatabaseInfo.Attach(file, repository);
                    return file;
                }
        }
    }

    /// <inheritdoc/>
    public SkyFile Deserialize(Stream stream)
    {
        var data = new byte[SkyFile.FileSize];
        stream.ReadExactly(data);
        return Deserialize(data);
    }

    /// <inheritdoc/>
    public async Task<SkyFile> DeserializeAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var data = new byte[SkyFile.FileSize];
        await stream.ReadExactlyAsync(data, cancellationToken).ConfigureAwait(false);
        return Deserialize(data);
    }

    /// <inheritdoc/>
    public byte[] Serialize(SkyFile file, SkyFileFormat format = SkyFileFormat.Plain)
    {
        var data = (byte[])file.RawData.Clone();
        Write(file, data, format);
        return data;
    }

    /// <inheritdoc/>
    public byte[] SerializeUninitialized(SkyFile file)
        => SkyFileLayout.BuildBlankDump(file.CharacterId, file.Variant);

    /// <inheritdoc/>
    public void Serialize(SkyFile file, Stream stream, SkyFileFormat format = SkyFileFormat.Plain)
    {
        var data = Serialize(file, format);
        stream.Write(data, 0, data.Length);
    }

    /// <inheritdoc/>
    public async Task SerializeAsync(SkyFile file, Stream stream, SkyFileFormat format = SkyFileFormat.Plain, CancellationToken cancellationToken = default)
    {
        var data = Serialize(file, format);
        await stream.WriteAsync(data, 0, data.Length, cancellationToken).ConfigureAwait(false);
    }

    private static void Write(SkyFile file, byte[] data, SkyFileFormat format)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(SkyFileLayout.CharacterIdOffset), file.CharacterId);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(SkyFileLayout.VariantOffset), file.Variant);
        SkyFileLayout.WritePermissions(data);

        switch (file)
        {
            case SkylanderFile sf:
                WriteNfcStats(data, sf);
                break;
            case VehicleFile vf:
                WriteVehicleStats(data, vf);
                break;
            case TrapFile tf:
                WriteTrapStats(data, tf);
                break;
            case CreationCrystalFile cf:
                WriteCyosStats(data, cf);
                break;
        }

        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(SkyFileLayout.HeaderCrcOffset), SkyFileCrc.ComputeHeader(data));

        if (format == SkyFileFormat.NFC)
            SkyFileCrypto.Encrypt(data);
    }

    private static void WriteNfcStats(byte[] data, SkylanderFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        var type4Base = SkyFileLayout.ResolveType4Base(data);
        ActivateVersionByte(data, sectionBase);

        WriteGold(data, sectionBase, file.Gold);
        WriteTimeOnPortal(data, sectionBase, file.TimeOnPortalSeconds);
        WriteExperience(data, sectionBase, type4Base, file.Experience);
        WriteHat(data, sectionBase, type4Base, file.HatEquipId);
        WriteSkillPath(data, sectionBase, file.SkillPath, file.UpgradesPurchased);
        WriteNickname(data, sectionBase, file.Nickname);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.HeroPointsOffset), file.HeroPoints);
        WriteHeroicChallenges(data, sectionBase, type4Base, file.HeroicChallenges);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset, file.FirstPlayed);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset, file.LastPlayed);
        WriteQuests(data, type4Base, file);
        WriteExtendedStats(data, sectionBase, type4Base, file);

        SkyFileCrc.UpdateNfcChecksums(data, sectionBase, type4Base);
    }

    private static void ReadNfcStats(byte[] data, SkylanderFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        var type4Base = SkyFileLayout.ResolveType4Base(data);

        file.Gold = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.GoldOffset));
        file.TimeOnPortalSeconds = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset));
        file.Experience = ReadExperience(data, sectionBase, type4Base);
        file.HatEquipId = ReadHat(data, sectionBase, type4Base);

        var byte0 = data[sectionBase + SkyFileLayout.SkillPathOffset];
        var byte1 = data[sectionBase + SkyFileLayout.UpgradesHighOffset];
        file.SkillPath = (SkylanderSkillPath)(byte0 & 0x03);
        file.UpgradesPurchased = (byte)(((byte0 >> 2) & 0x3F) | ((byte1 & 0x03) << 6));

        file.Nickname = ReadNickname(data, sectionBase);
        file.HeroPoints = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.HeroPointsOffset));
        file.HeroicChallenges = ReadHeroicChallenges(data, sectionBase, type4Base);
        file.FirstPlayed = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset);
        file.LastPlayed = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset);
        ReadQuests(data, type4Base, file);
        ReadExtendedStats(data, sectionBase, type4Base, file);
    }

    // Flags2 (type4Base+0x04) packs the upgrade high bits (10-13), both accolade ranks, and the element
    // collection counts. We own bits 0-5 (wow pow + alt path + Giants accolade) and 9-10 (SSF accolade);
    // the element-collection bits (6-8, 11-12) and reserved bits are preserved on write.
    private const ushort Flags2OwnedMask = 0b0000_0110_0011_1111;

    private static void ReadExtendedStats(byte[] data, int sectionBase, int type4Base, SkylanderFile file)
    {
        file.PlatformFlags2011 = data[sectionBase + SkyFileLayout.PlatformFlags2011Offset];
        file.PlatformFlags2013 = data[sectionBase + SkyFileLayout.PlatformFlags2013Offset];
        file.OwnerId = BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.OwnerIdOffset));
        file.Trinket = data[type4Base + SkyFileLayout.TrinketOffset];
        file.BattlegroundsFlags = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(type4Base + SkyFileLayout.BattlegroundsOffset));

        var flags2 = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.Flags2Offset));
        file.WowPowPurchased = (flags2 & 0x01) != 0;
        file.AlternatePathUpgrades = (byte)((flags2 >> 1) & 0x07);
        file.AccoladeRankGiants = (byte)((flags2 >> 4) & 0x03);
        file.AccoladeRankSwapForce = (byte)((flags2 >> 9) & 0x03);
    }

    private static void WriteExtendedStats(byte[] data, int sectionBase, int type4Base, SkylanderFile file)
    {
        data[sectionBase + SkyFileLayout.PlatformFlags2011Offset] = file.PlatformFlags2011;
        data[sectionBase + SkyFileLayout.PlatformFlags2013Offset] = file.PlatformFlags2013;
        BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.OwnerIdOffset), file.OwnerId);
        data[type4Base + SkyFileLayout.TrinketOffset] = file.Trinket;
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(type4Base + SkyFileLayout.BattlegroundsOffset), file.BattlegroundsFlags);

        var flags2 = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.Flags2Offset));
        flags2 &= unchecked((ushort)~Flags2OwnedMask);
        flags2 |= (ushort)(file.WowPowPurchased ? 0x01 : 0);
        flags2 |= (ushort)((file.AlternatePathUpgrades & 0x07) << 1);
        flags2 |= (ushort)((file.AccoladeRankGiants & 0x03) << 4);
        flags2 |= (ushort)((file.AccoladeRankSwapForce & 0x03) << 9);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.Flags2Offset), flags2);
    }

    private static void WriteVehicleStats(byte[] data, VehicleFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        var type4Base = SkyFileLayout.ResolveType4Base(data);
        ActivateVersionByte(data, sectionBase);

        WriteUInt24(data, sectionBase, file.Experience);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset), file.CumulativeSeconds);
        WriteUInt24(data, sectionBase + SkyFileLayout.VehicleFlagsOffset, file.VehicleFlags);
        data[sectionBase + SkyFileLayout.PlatformFlags2011Offset] = file.PlatformFlags2011;
        data[sectionBase + SkyFileLayout.PlatformFlags2013Offset] = file.PlatformFlags2013;
        data[sectionBase + SkyFileLayout.VehicleDecorationOffset] = file.Decoration;
        data[sectionBase + SkyFileLayout.VehicleTopperOffset] = file.Topper;
        data[sectionBase + SkyFileLayout.VehicleNeonOffset] = file.Neon;
        data[sectionBase + SkyFileLayout.VehicleShoutOffset] = file.Shout;
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.VehicleModFlagsOffset), file.ModFlags);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset, file.LastPlaced);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset, file.LastReset);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.GearbitsOffset), file.Gearbits);

        SkyFileCrc.UpdateNfcChecksums(data, sectionBase, type4Base);
    }

    private static void ReadVehicleStats(byte[] data, VehicleFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        var type4Base = SkyFileLayout.ResolveType4Base(data);

        file.Experience = ReadUInt24(data, sectionBase);
        file.CumulativeSeconds = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset));
        file.VehicleFlags = ReadUInt24(data, sectionBase + SkyFileLayout.VehicleFlagsOffset);
        file.PlatformFlags2011 = data[sectionBase + SkyFileLayout.PlatformFlags2011Offset];
        file.PlatformFlags2013 = data[sectionBase + SkyFileLayout.PlatformFlags2013Offset];
        file.Decoration = data[sectionBase + SkyFileLayout.VehicleDecorationOffset];
        file.Topper = data[sectionBase + SkyFileLayout.VehicleTopperOffset];
        file.Neon = data[sectionBase + SkyFileLayout.VehicleNeonOffset];
        file.Shout = data[sectionBase + SkyFileLayout.VehicleShoutOffset];
        file.ModFlags = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.VehicleModFlagsOffset));
        file.LastPlaced = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset);
        file.LastReset = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset);
        file.Gearbits = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.GearbitsOffset));
    }

    private static void WriteTrapStats(byte[] data, TrapFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        ActivateVersionByte(data, sectionBase);

        data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapPreTrappedStructOffset)] = (byte)(file.HasPreTrappedVillain ? 1 : 0);
        data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapUniqueCountStructOffset)] = file.UniqueVillainsCaptured;
        data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapVariantVillainStructOffset)] = file.VariantVillainId;

        WriteVillain(data, sectionBase, SkyFileLayout.TrapActiveVillainStructOffset, file.ActiveVillain);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            WriteVillain(data, sectionBase, CachedVillainStructOffset(i), file.CachedVillains[i]);

        SkyFileCrc.UpdateTrapChecksums(data, sectionBase);
    }

    private static void ReadTrapStats(byte[] data, TrapFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);

        file.HasPreTrappedVillain = data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapPreTrappedStructOffset)] != 0;
        file.UniqueVillainsCaptured = data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapUniqueCountStructOffset)];
        file.VariantVillainId = data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.TrapVariantVillainStructOffset)];

        ReadVillain(data, sectionBase, SkyFileLayout.TrapActiveVillainStructOffset, file.ActiveVillain);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            ReadVillain(data, sectionBase, CachedVillainStructOffset(i), file.CachedVillains[i]);
    }

    private static int CachedVillainStructOffset(int index)
        => SkyFileLayout.TrapFirstCachedVillainStructOffset + index * SkyFileLayout.TrapCachedVillainStride;

    private static void WriteVillain(byte[] data, int sectionBase, int villainBase, TrappedVillain villain)
    {
        data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainIdStructOffset)] = villain.VillainId;
        data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainEvolvedStructOffset)] = (byte)(villain.Evolved ? 1 : 0);
        data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainHatStructOffset)] = villain.Hat;
        data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainTrinketStructOffset)] = villain.Trinket;
        WriteStructString(data, sectionBase, villainBase + SkyFileLayout.VillainNicknameStructOffset, villain.Nickname, SkyFileLayout.VillainNicknameByteLength);
    }

    private static void ReadVillain(byte[] data, int sectionBase, int villainBase, TrappedVillain villain)
    {
        villain.VillainId = data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainIdStructOffset)];
        villain.Evolved = data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainEvolvedStructOffset)] != 0;
        villain.Hat = data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainHatStructOffset)];
        villain.Trinket = data[SkyFileLayout.StructToPhysical(sectionBase, villainBase + SkyFileLayout.VillainTrinketStructOffset)];
        villain.Nickname = ReadStructString(data, sectionBase, villainBase + SkyFileLayout.VillainNicknameStructOffset, SkyFileLayout.VillainNicknameByteLength);
    }

    // Writes a UTF-16LE string into a trailer-crossing struct field, per byte via StructToPhysical, zero-padded.
    private static void WriteStructString(byte[] data, int sectionBase, int structOffset, string? value, int byteLength)
    {
        var encoded = new byte[byteLength];
        if (!string.IsNullOrEmpty(value))
        {
            var src = Encoding.Unicode.GetBytes(value);
            Array.Copy(src, encoded, Math.Min(src.Length, byteLength));
        }

        for (var i = 0; i < byteLength; i++)
            data[SkyFileLayout.StructToPhysical(sectionBase, structOffset + i)] = encoded[i];
    }

    private static string? ReadStructString(byte[] data, int sectionBase, int structOffset, int byteLength)
    {
        var buf = new byte[byteLength];
        for (var i = 0; i < byteLength; i++)
            buf[i] = data[SkyFileLayout.StructToPhysical(sectionBase, structOffset + i)];

        var raw = Encoding.Unicode.GetString(buf);
        var terminatorIndex = raw.IndexOf('\0');
        var value = terminatorIndex >= 0 ? raw[..terminatorIndex] : raw;
        return value.Length == 0 ? null : value;
    }

    private static void WriteCyosStats(byte[] data, CreationCrystalFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);
        ActivateVersionByte(data, sectionBase);

        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.GoldOffset), file.Money);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset), file.CumulativeSeconds);
        data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.CyosElementStructOffset)] = file.Element;
        WriteStructString(data, sectionBase, SkyFileLayout.CyosNicknameStructOffset, file.Nickname, SkyFileLayout.CyosNicknameByteLength);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset, file.LastPlaced);
        WritePlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset, file.LastReset);
        WriteCyosAppearance(data, sectionBase, file.Appearance);

        SkyFileCrc.UpdateCyosChecksums(data, sectionBase);
    }

    private static void ReadCyosStats(byte[] data, CreationCrystalFile file)
    {
        var sectionBase = SkyFileLayout.ResolveSectionBase(data);

        file.Money = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.GoldOffset));
        file.CumulativeSeconds = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset));
        file.Element = data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.CyosElementStructOffset)];
        file.Nickname = ReadStructString(data, sectionBase, SkyFileLayout.CyosNicknameStructOffset, SkyFileLayout.CyosNicknameByteLength);
        file.LastPlaced = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.LastPlayedOffset);
        file.LastReset = ReadPlayedTimestamp(data, sectionBase + SkyFileLayout.FirstPlayedOffset);
        ReadCyosAppearance(data, sectionBase, file.Appearance);
    }

    private static void ReadCyosAppearance(byte[] data, int sectionBase, CyosAppearance appearance)
    {
        var buffer = GatherCyosBytes(data, sectionBase);
        var reader = new SkyBitReader(buffer);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
            appearance.Values[i] = reader.Read(CyosAppearance.Schema[i].Bits);
    }

    private static void WriteCyosAppearance(byte[] data, int sectionBase, CyosAppearance appearance)
    {
        // Start from the existing bytes so any unused trailing bits beyond the schema survive the write.
        var buffer = GatherCyosBytes(data, sectionBase);
        var writer = new SkyBitWriter(buffer);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
            writer.Write(appearance.Values[i], CyosAppearance.Schema[i].Bits);

        for (var i = 0; i < buffer.Length; i++)
            data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.CyosDataStructOffset + i)] = buffer[i];
    }

    private static byte[] GatherCyosBytes(byte[] data, int sectionBase)
    {
        var buffer = new byte[CyosAppearance.ByteLength];
        for (var i = 0; i < buffer.Length; i++)
            buffer[i] = data[SkyFileLayout.StructToPhysical(sectionBase, SkyFileLayout.CyosDataStructOffset + i)];
        return buffer;
    }

    private static void ActivateVersionByte(byte[] data, int sectionBase)
    {
        var versionByte = sectionBase == SkyFileLayout.SectionABase ? SkyFileLayout.SectionAVersionByte : SkyFileLayout.SectionBVersionByte;
        if (data[versionByte] == 0)
            data[versionByte] = 1;
    }

    private static void WriteGold(byte[] data, int sectionBase, ushort gold)
        => BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.GoldOffset), gold);

    private static void WriteTimeOnPortal(byte[] data, int sectionBase, uint seconds)
        => BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.TimeOnPortalOffset), seconds);

    private static void WriteExperience(byte[] data, int sectionBase, int type4Base, uint experience)
    {
        // A real figure splits its total across the 2011/2012/2013 slots however the game that wrote it
        // chose; re-encoding an unchanged total would reshuffle those bytes, so only rewrite on a real edit.
        if (ReadExperience(data, sectionBase, type4Base) == experience)
            return;

        const uint expALimit = 33000u;
        const uint expBLimit = 96500u;
        const uint expCLimit = 162035u;

        if (experience <= expALimit)
        {
            WriteExpA(data, sectionBase, experience);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceBOffset), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceCOffset), 0);
            data[type4Base + SkyFileLayout.ExperienceOverflowOffset] = 0;
        }
        else if (experience <= expBLimit)
        {
            WriteExpA(data, sectionBase, expALimit);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceBOffset), (ushort)(experience - expALimit));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceCOffset), 0);
            data[type4Base + SkyFileLayout.ExperienceOverflowOffset] = 0;
        }
        else if (experience <= expCLimit)
        {
            WriteExpA(data, sectionBase, expALimit);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceBOffset), (ushort)(expBLimit - expALimit));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceCOffset), (ushort)(experience - expBLimit));
            data[type4Base + SkyFileLayout.ExperienceOverflowOffset] = 0;
        }
        else
        {
            // overflow is 1-based, not 0-based, matching the real format's encoding.
            var remainder = experience - expCLimit - 1;
            var overflow = 1 + (remainder / 65536);
            WriteExpA(data, sectionBase, expALimit);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceBOffset), (ushort)(expBLimit - expALimit));
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceCOffset), (ushort)(remainder % 65536));
            data[type4Base + SkyFileLayout.ExperienceOverflowOffset] = (byte)overflow;
        }
    }

    // expA is 24-bit (sectionBase+0..+2), not 16-bit.
    private static void WriteExpA(byte[] data, int sectionBase, uint value)
        => WriteUInt24(data, sectionBase, value);

    private static uint ReadUInt24(byte[] data, int offset)
        => (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16));

    private static void WriteUInt24(byte[] data, int offset, uint value)
    {
        data[offset] = (byte)value;
        data[offset + 1] = (byte)(value >> 8);
        data[offset + 2] = (byte)(value >> 16);
    }

    private static uint ReadExperience(byte[] data, int sectionBase, int type4Base)
    {
        var expA = ReadUInt24(data, sectionBase);
        uint expB = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceBOffset));
        uint expC = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(type4Base + SkyFileLayout.ExperienceCOffset));
        uint overflow = data[type4Base + SkyFileLayout.ExperienceOverflowOffset];
        return expA + expB + expC + (overflow * 65536u);
    }

    private static void WriteHat(byte[] data, int sectionBase, int type4Base, ushort hatId)
    {
        data[sectionBase + SkyFileLayout.HatSlotAOffset] = 0;
        data[type4Base + SkyFileLayout.HatSlotBOffset] = 0;
        data[type4Base + SkyFileLayout.HatSlotCOffset] = 0;
        data[type4Base + SkyFileLayout.HatSlotDOffset] = 0;

        if (hatId < SkyFileLayout.HatSlotBThreshold)
            data[sectionBase + SkyFileLayout.HatSlotAOffset] = (byte)hatId;
        else if (hatId < SkyFileLayout.HatSlotCThreshold)
            data[type4Base + SkyFileLayout.HatSlotBOffset] = (byte)hatId;
        else if (hatId < SkyFileLayout.HatSlotDThreshold)
            data[type4Base + SkyFileLayout.HatSlotCOffset] = (byte)hatId;
        else
            data[type4Base + SkyFileLayout.HatSlotDOffset] = (byte)(hatId - SkyFileLayout.HatSlotDBias);
    }

    private static ushort ReadHat(byte[] data, int sectionBase, int type4Base)
    {
        // Checked highest-priority first: slot D down to slot A last.
        var hatA = data[sectionBase + SkyFileLayout.HatSlotAOffset];
        var hatB = data[type4Base + SkyFileLayout.HatSlotBOffset];
        var hatC = data[type4Base + SkyFileLayout.HatSlotCOffset];
        var hatD = data[type4Base + SkyFileLayout.HatSlotDOffset];
        if (hatD != 0)
            return (ushort)(hatD + SkyFileLayout.HatSlotDBias);
        if (hatC != 0)
            return hatC;
        if (hatB != 0)
            return hatB;
        if (hatA != 0)
            return hatA;
        return 0;
    }

    private static void WriteSkillPath(byte[] data, int sectionBase, SkylanderSkillPath skillPath, byte upgradesPurchased)
    {
        data[sectionBase + SkyFileLayout.SkillPathOffset] = (byte)((byte)skillPath | ((upgradesPurchased & 0x3F) << 2));
        // Only the low two bits of this byte belong to the upgrade field; the rest is Flags1's element-
        // collection count, which must survive a write untouched.
        var high = data[sectionBase + SkyFileLayout.UpgradesHighOffset];
        data[sectionBase + SkyFileLayout.UpgradesHighOffset] = (byte)((high & ~0x03) | ((upgradesPurchased >> 6) & 0x03));
    }

    // Two independent 16-byte halves, not one 32-byte span: the trailer block at sectionBase+0x30..
    // +0x3F between them is unwritable on real hardware, so the second half sits at +0x40, not +0x30.
    private const int NicknameFirstHalfOffset = 0x20;
    private const int NicknameSecondHalfOffset = 0x40;
    private const int NicknameHalfByteLength = 16;

    private static void WriteNickname(byte[] data, int sectionBase, string? nickname)
    {
        var firstHalfOffset = sectionBase + NicknameFirstHalfOffset;
        var secondHalfOffset = sectionBase + NicknameSecondHalfOffset;

        Array.Clear(data, firstHalfOffset, NicknameHalfByteLength);
        Array.Clear(data, secondHalfOffset, NicknameHalfByteLength);

        if (string.IsNullOrEmpty(nickname))
            return;

        var encoded = Encoding.Unicode.GetBytes(nickname);
        var firstHalfLength = Math.Min(encoded.Length, NicknameHalfByteLength);
        Array.Copy(encoded, 0, data, firstHalfOffset, firstHalfLength);

        if (encoded.Length <= NicknameHalfByteLength)
            return;

        var secondHalfLength = Math.Min(encoded.Length - NicknameHalfByteLength, NicknameHalfByteLength);
        Array.Copy(encoded, NicknameHalfByteLength, data, secondHalfOffset, secondHalfLength);
    }

    // Stale bytes can follow the terminator in real dumps - cut at the first '\0' rather than
    // TrimEnd, which only strips from the very end.
    private static string? ReadNickname(byte[] data, int sectionBase)
    {
        var raw = Encoding.Unicode.GetString(data, sectionBase + NicknameFirstHalfOffset, NicknameHalfByteLength)
            + Encoding.Unicode.GetString(data, sectionBase + NicknameSecondHalfOffset, NicknameHalfByteLength);
        var terminatorIndex = raw.IndexOf('\0');
        var nickname = terminatorIndex >= 0 ? raw[..terminatorIndex] : raw;
        return nickname.Length == 0 ? null : nickname;
    }

    // 56-bit mask: low 32 (SSA) at sectionBase+0x56, high 24 (Giants uint24) at type4Base+0x12..+0x14.
    private static void WriteHeroicChallenges(byte[] data, int sectionBase, int type4Base, ulong challenges)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.HeroicChallengesLowOffset), (uint)(challenges & 0xFFFFFFFF));
        data[type4Base + SkyFileLayout.HeroicChallengesMidOffset] = (byte)((challenges >> 32) & 0xFF);
        data[type4Base + SkyFileLayout.HeroicChallengesHighOffset] = (byte)((challenges >> 40) & 0xFF);
        data[type4Base + SkyFileLayout.HeroicChallengesTopOffset] = (byte)((challenges >> 48) & 0xFF);
    }

    private static ulong ReadHeroicChallenges(byte[] data, int sectionBase, int type4Base)
    {
        ulong challenges = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(sectionBase + SkyFileLayout.HeroicChallengesLowOffset));
        challenges |= (ulong)data[type4Base + SkyFileLayout.HeroicChallengesMidOffset] << 32;
        challenges |= (ulong)data[type4Base + SkyFileLayout.HeroicChallengesHighOffset] << 40;
        challenges |= (ulong)data[type4Base + SkyFileLayout.HeroicChallengesTopOffset] << 48;
        return challenges;
    }

    // Byte C (+0x17): bit 5 = ArenaArtistComplete, bit 4 = HeroicChallengerComplete.
    // Byte E (+0x19) bits 3-7 are an unimplemented per-character quest counter (see SkylanderFile.cs).
    private static void WriteQuests(byte[] data, int type4Base, SkylanderFile file)
    {
        data[type4Base + SkyFileLayout.QuestByteAOffset] = (byte)(file.MonsterMasherProgress & 0xFF);

        var byteB = (byte)((file.MonsterMasherProgress >> 8) & 0x03);
        byteB |= (byte)((file.BattleChampProgress & 0x0F) << 2);
        byteB |= (byte)((file.ChowHoundProgress & 0x03) << 6);
        data[type4Base + SkyFileLayout.QuestByteBOffset] = byteB;

        data[type4Base + SkyFileLayout.QuestByteCOffset] = (byte)(((file.ChowHoundProgress >> 2) & 0x0F)
            | (file.HeroicChallengerComplete ? 0x10 : 0)
            | (file.ArenaArtistComplete ? 0x20 : 0)
            | ((file.ElementalistProgress & 0x03) << 6));

        data[type4Base + SkyFileLayout.QuestByteDOffset] = (byte)((file.ElementalistProgress >> 2) & 0xFF);

        data[type4Base + SkyFileLayout.QuestByteEOffset] = (byte)((data[type4Base + SkyFileLayout.QuestByteEOffset] & 0xF8) | ((file.ElementalistProgress >> 10) & 0x07));

        data[type4Base + SkyFileLayout.BadguyBasherLowOffset] = (byte)(file.BadguyBasherProgress & 0xFF);
        data[type4Base + SkyFileLayout.BadguyBasherHighOffset] = (byte)((data[type4Base + SkyFileLayout.BadguyBasherHighOffset] & ~0x03) | ((file.BadguyBasherProgress >> 8) & 0x03));
    }

    private static void ReadQuests(byte[] data, int type4Base, SkylanderFile file)
    {
        var a = data[type4Base + SkyFileLayout.QuestByteAOffset];
        var b = data[type4Base + SkyFileLayout.QuestByteBOffset];
        var c = data[type4Base + SkyFileLayout.QuestByteCOffset];
        var d = data[type4Base + SkyFileLayout.QuestByteDOffset];
        var e = data[type4Base + SkyFileLayout.QuestByteEOffset];

        file.MonsterMasherProgress = (ushort)(a | ((b & 0x03) << 8));
        file.BattleChampProgress = (byte)((b & 0x3C) >> 2);
        file.ChowHoundProgress = (byte)(((b & 0xC0) >> 6) | ((c & 0x0F) << 2));
        file.HeroicChallengerComplete = (c & 0x10) != 0;
        file.ArenaArtistComplete = (c & 0x20) != 0;
        file.ElementalistProgress = (ushort)(((c & 0xC0) >> 6) | (d << 2) | ((e & 0x07) << 10));

        file.BadguyBasherProgress = (ushort)(data[type4Base + SkyFileLayout.BadguyBasherLowOffset] | ((data[type4Base + SkyFileLayout.BadguyBasherHighOffset] & 0x03) << 8));
    }

    // FirstPlayed and LastPlayed share this layout, one page apart (sectionBase+0x60 vs +0x50).
    private static void WritePlayedTimestamp(byte[] data, int offset, DateTime? value)
    {
        if (value is not DateTime v)
        {
            Array.Clear(data, offset, SkyFileLayout.PlayedTimestampByteLength);
            return;
        }

        data[offset] = (byte)v.Minute;
        data[offset + 1] = (byte)v.Hour;
        data[offset + 2] = (byte)v.Day;
        data[offset + 3] = (byte)v.Month;
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset + 4), (ushort)v.Year);
    }

    private static DateTime? ReadPlayedTimestamp(byte[] data, int offset)
    {
        var minute = data[offset];
        var hour = data[offset + 1];
        var day = data[offset + 2];
        var month = data[offset + 3];
        var year = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset + 4));

        if (year == 0 || month == 0 || day == 0)
            return null;

        try
        {
            return new DateTime(year, month, day, hour, minute, 0);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private SkyObjectType ResolveType(ushort characterId)
    {
        var entry = repository.FindEntry(characterId);
        if (entry is null)
            return SkyObjectType.Skylander;

        // Creation Crystals are catalogued as Skylanders with a subtype; route them to the CYOS model.
        if (entry.Type == SkyObjectType.CreationCrystal || entry is SkylanderEntry { SubType: SkylanderSubType.CreationCrystal })
            return SkyObjectType.CreationCrystal;

        return entry.Type;
    }
}
