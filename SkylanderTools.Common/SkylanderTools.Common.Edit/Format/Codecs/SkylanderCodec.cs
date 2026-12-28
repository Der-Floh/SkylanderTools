using System.Text;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Format.Codecs;

/// <summary>Converts the save data of Skylanders.</summary>
internal sealed class SkylanderCodec() : FigureCodec<SkylanderFile>(SaveLayout.Figure, data => new SkylanderFile(data))
{
    private const int NicknameLength = SkylanderFile.MaxNicknameLength * sizeof(char);

    private const int SpyrosAdventureExperienceOffset = 0x00;
    private const int GoldOffset = 0x03;
    private const int UpgradesOffset = 0x10;
    private const int SpyrosAdventureHatOffset = 0x14;
    private const int OwnerIdOffset = 0x18;
    private const int SpyrosAdventureChallengesOffset = 0x46;
    private const int HeroPointsOffset = 0x4A;
    private const int GiantsExperienceOffset = 0x73;
    private const int GiantsHatOffset = 0x75;
    private const int ExtraUpgradesOffset = 0x76;
    private const int SwapForceExperienceOffset = 0x78;
    private const int SwapForceHatOffset = 0x7C;
    private const int TrinketOffset = 0x7D;
    private const int SuperChargersHatOffset = 0x7E;
    private const int BattlegroundsOffset = 0x80;
    private const int GiantsChallengesOffset = 0x84;
    private const int GiantsQuestsOffset = 0x87;
    private const int SwapForceQuestsOffset = 0x97;
    private const int QuestsLength = 9;
    private const int OwnQuestLength = 16;

    private const int FirstGiantsHat = 46;
    private const int FirstSwapForceHat = 97;
    private const int FirstSuperChargersHat = 256;

    private const int GiantsChallengesShift = 32;

    private static readonly BitField SkillPathBits = new(0, 2);
    private static readonly BitField UpgradeBits = new(2, 8);

    private static readonly BitField WowPowBits = new(0, 1);
    private static readonly BitField AlternatePathBits = new(1, 3);
    private static readonly BitField GiantsAccoladeBits = new(4, 2);
    private static readonly BitField SwapForceAccoladeBits = new(9, 2);

    protected override void Read(SaveData save, SkylanderFile file)
    {
        var (main, extension) = (save.Main, save.Extension);

        file.Experience = ReadExperience(save);
        file.Gold = main.ReadUInt16(GoldOffset);
        file.TimeOnPortalSeconds = main.ReadUInt32(TimeOnPortalOffset);
        file.PlatformFlags2011 = main[PlatformFlags2011Offset];
        file.PlatformFlags2013 = main[PlatformFlags2013Offset];
        file.OwnerId = main.ReadUInt64(OwnerIdOffset);
        file.Nickname = main.ReadText(NicknameOffset, NicknameLength, Encoding.Unicode);
        file.LastPlayed = main.ReadTimestamp(LastPlacedOffset);
        file.HeroPoints = main.ReadUInt16(HeroPointsOffset);
        file.FirstPlayed = main.ReadTimestamp(LastResetOffset);

        file.HatEquipId = ReadHat(save);
        file.Trinket = extension[TrinketOffset];
        file.BattlegroundsFlags = extension.ReadUInt32(BattlegroundsOffset);
        file.HeroicChallenges = main.ReadUInt32(SpyrosAdventureChallengesOffset)
            | ((ulong)extension.ReadUInt24(GiantsChallengesOffset) << GiantsChallengesShift);

        var upgrades = main.ReadUInt24(UpgradesOffset);
        file.SkillPath = (SkylanderSkillPath)SkillPathBits.Get(upgrades);
        file.UpgradesPurchased = (byte)UpgradeBits.Get(upgrades);

        uint extraUpgrades = extension.ReadUInt16(ExtraUpgradesOffset);
        file.WowPowPurchased = WowPowBits.Get(extraUpgrades) != 0;
        file.AlternatePathUpgrades = (byte)AlternatePathBits.Get(extraUpgrades);
        file.AccoladeRankGiants = (byte)GiantsAccoladeBits.Get(extraUpgrades);
        file.AccoladeRankSwapForce = (byte)SwapForceAccoladeBits.Get(extraUpgrades);

        ReadQuests(extension, file);
    }

    protected override void Write(SkylanderFile file, SaveData save)
    {
        var (main, extension) = (save.Main, save.Extension);

        WriteExperience(file, save);
        main.WriteUInt16(GoldOffset, file.Gold);
        main.WriteUInt32(TimeOnPortalOffset, file.TimeOnPortalSeconds);
        main[PlatformFlags2011Offset] = file.PlatformFlags2011;
        main[PlatformFlags2013Offset] = file.PlatformFlags2013;
        main.WriteUInt64(OwnerIdOffset, file.OwnerId);
        main.WriteText(NicknameOffset, NicknameLength, Encoding.Unicode, file.Nickname);
        main.WriteTimestamp(LastPlacedOffset, file.LastPlayed);
        main.WriteUInt16(HeroPointsOffset, file.HeroPoints);
        main.WriteTimestamp(LastResetOffset, file.FirstPlayed);

        WriteHat(file, save);
        extension[TrinketOffset] = file.Trinket;
        extension.WriteUInt32(BattlegroundsOffset, file.BattlegroundsFlags);
        main.WriteUInt32(SpyrosAdventureChallengesOffset, (uint)file.HeroicChallenges);
        extension.WriteUInt24(GiantsChallengesOffset, (uint)(file.HeroicChallenges >> GiantsChallengesShift));

        var upgrades = main.ReadUInt24(UpgradesOffset);
        upgrades = SkillPathBits.Set(upgrades, (uint)file.SkillPath);
        upgrades = UpgradeBits.Set(upgrades, file.UpgradesPurchased);
        main.WriteUInt24(UpgradesOffset, upgrades);

        uint extraUpgrades = extension.ReadUInt16(ExtraUpgradesOffset);
        extraUpgrades = WowPowBits.Set(extraUpgrades, file.WowPowPurchased ? 1u : 0u);
        extraUpgrades = AlternatePathBits.Set(extraUpgrades, file.AlternatePathUpgrades);
        extraUpgrades = GiantsAccoladeBits.Set(extraUpgrades, file.AccoladeRankGiants);
        extraUpgrades = SwapForceAccoladeBits.Set(extraUpgrades, file.AccoladeRankSwapForce);
        extension.WriteUInt16(ExtraUpgradesOffset, (ushort)extraUpgrades);

        WriteQuests(file, extension);
    }

    private static uint ReadExperience(SaveData save)
        => save.Main.ReadUInt24(SpyrosAdventureExperienceOffset)
            + save.Extension.ReadUInt16(GiantsExperienceOffset)
            + save.Extension.ReadUInt32(SwapForceExperienceOffset);

    private static void WriteExperience(SkylanderFile file, SaveData save)
    {
        // Games split the total in different ways, so an unchanged total keeps its split.
        if (file.Experience == ReadExperience(save))
            return;

        var spyrosAdventure = Math.Min(file.Experience, SkylanderLevels.SpyrosAdventureExperienceCap);
        var giants = Math.Min(file.Experience - spyrosAdventure, SkylanderLevels.GetGiantsExperienceCap(file.Variant));

        save.Main.WriteUInt24(SpyrosAdventureExperienceOffset, spyrosAdventure);
        save.Extension.WriteUInt16(GiantsExperienceOffset, (ushort)giants);
        save.Extension.WriteUInt32(SwapForceExperienceOffset, file.Experience - spyrosAdventure - giants);
    }

    // Every game added its own slot. Since SWAP Force the newest slot in use wins.
    private static ushort ReadHat(SaveData save)
    {
        var superChargersHat = save.Extension[SuperChargersHatOffset];
        if (superChargersHat != 0)
            return (ushort)(FirstSuperChargersHat + superChargersHat);

        var swapForceHat = save.Extension[SwapForceHatOffset];
        if (swapForceHat != 0)
            return swapForceHat;

        var giantsHat = save.Extension[GiantsHatOffset];
        return giantsHat != 0 ? giantsHat : save.Main.ReadUInt16(SpyrosAdventureHatOffset);
    }

    private static void WriteHat(SkylanderFile file, SaveData save)
    {
        // Games may keep the same hat in several slots, so an unchanged hat keeps its slots.
        var hat = file.HatEquipId;
        if (hat == ReadHat(save))
            return;

        save.Main.WriteUInt16(SpyrosAdventureHatOffset, hat < FirstGiantsHat ? hat : (ushort)0);

        var extension = save.Extension;
        extension[GiantsHatOffset] = (byte)(hat is >= FirstGiantsHat and < FirstSwapForceHat ? hat : 0);
        extension[SwapForceHatOffset] = (byte)(hat is >= FirstSwapForceHat and < FirstSuperChargersHat ? hat : 0);
        extension[SuperChargersHatOffset] = (byte)(hat >= FirstSuperChargersHat ? hat - FirstSuperChargersHat : 0);
    }

    private static void ReadQuests(SaveArea extension, SkylanderFile file)
    {
        var giants = new SkyBitReader(extension.ReadBytes(GiantsQuestsOffset, QuestsLength));
        file.MonsterMasherProgress = (ushort)giants.Read(10);
        file.BattleChampProgress = (byte)giants.Read(4);
        file.ChowHoundProgress = (byte)giants.Read(6);
        file.HeroicChallengerComplete = giants.ReadFlag();
        file.ArenaArtistComplete = giants.ReadFlag();
        file.ElementalistProgress = (ushort)giants.Read(13);
        if (GetGiantsQuestLengths(file.Entry?.Element) is var (first, second))
        {
            file.GiantsElementalQuest1Progress = (ushort)giants.Read(first);
            file.GiantsElementalQuest2Progress = (ushort)giants.Read(second);
            file.GiantsOwnQuestProgress = (ushort)giants.Read(OwnQuestLength);
        }

        var swapForce = new SkyBitReader(extension.ReadBytes(SwapForceQuestsOffset, QuestsLength));
        file.BadguyBasherProgress = (ushort)swapForce.Read(10);
        file.FruitFrontiersmanProgress = (byte)swapForce.Read(4);
        file.FlawlessChallengerComplete = swapForce.ReadFlag();
        file.TrueGladiatorProgress = (byte)swapForce.Read(4);
        file.TotallyMaxedOutComplete = swapForce.ReadFlag();
        file.SwapForceElementalistProgress = (ushort)swapForce.Read(13);
        file.SwapForceElementalQuest1Progress = (ushort)swapForce.Read(8);
        file.SwapForceElementalQuest2Progress = (ushort)swapForce.Read(9);
        file.SwapForceOwnQuestProgress = (ushort)swapForce.Read(OwnQuestLength);
    }

    private static void WriteQuests(SkylanderFile file, SaveArea extension)
    {
        var giantsQuests = extension.ReadBytes(GiantsQuestsOffset, QuestsLength);
        var giants = new SkyBitWriter(giantsQuests);
        giants.Write(file.MonsterMasherProgress, 10);
        giants.Write(file.BattleChampProgress, 4);
        giants.Write(file.ChowHoundProgress, 6);
        giants.WriteFlag(file.HeroicChallengerComplete);
        giants.WriteFlag(file.ArenaArtistComplete);
        giants.Write(file.ElementalistProgress, 13);
        if (GetGiantsQuestLengths(file.Entry?.Element) is var (first, second))
        {
            giants.Write(file.GiantsElementalQuest1Progress, first);
            giants.Write(file.GiantsElementalQuest2Progress, second);
            giants.Write(file.GiantsOwnQuestProgress, OwnQuestLength);
        }
        extension.WriteBytes(GiantsQuestsOffset, giantsQuests);

        var swapForceQuests = extension.ReadBytes(SwapForceQuestsOffset, QuestsLength);
        var swapForce = new SkyBitWriter(swapForceQuests);
        swapForce.Write(file.BadguyBasherProgress, 10);
        swapForce.Write(file.FruitFrontiersmanProgress, 4);
        swapForce.WriteFlag(file.FlawlessChallengerComplete);
        swapForce.Write(file.TrueGladiatorProgress, 4);
        swapForce.WriteFlag(file.TotallyMaxedOutComplete);
        swapForce.Write(file.SwapForceElementalistProgress, 13);
        swapForce.Write(file.SwapForceElementalQuest1Progress, 8);
        swapForce.Write(file.SwapForceElementalQuest2Progress, 9);
        swapForce.Write(file.SwapForceOwnQuestProgress, OwnQuestLength);
        extension.WriteBytes(SwapForceQuestsOffset, swapForceQuests);
    }

    // Giants gives a quest only as many bits as its goal needs, so the place of the last quests depends on the element.
    private static (int First, int Second)? GetGiantsQuestLengths(SkylanderElement? element) => element switch
    {
        SkylanderElement.Air => (5, 9),
        SkylanderElement.Earth => (5, 5),
        SkylanderElement.Fire => (5, 1),
        SkylanderElement.Water => (1, 5),
        SkylanderElement.Life => (8, 8),
        SkylanderElement.Undead => (2, 1),
        SkylanderElement.Magic => (5, 1),
        SkylanderElement.Tech => (6, 5),
        _ => null,
    };

    private readonly record struct BitField(int Shift, int Count)
    {
        private uint Mask => ((1u << Count) - 1) << Shift;

        public uint Get(uint flags) => (flags & Mask) >> Shift;

        public uint Set(uint flags, uint value) => (flags & ~Mask) | ((value << Shift) & Mask);
    }
}
