using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class CatalogIntegrityTests
{
    private static readonly HashSet<string> FiguresWithoutArtwork =
    [
        "Skylander/3011_0x2404.webp",
        "Skylander/9_0x3804.webp",
        "Skylander/32_0x3809.webp",
        "Skylander/32_0x3810.webp",
        "Skylander/103_0x3801.webp",
        "Skylander/462_0x3004.webp",
        "Item/308_0x3000.webp",
        "Trap/211_0x3004.webp",
        "Trap/217_0x3002.webp",
        "Skylander/3415_0x450f.webp",
        "Skylander/3425_0x450f.webp",
        "Skylander/3527_0x4100.webp",
        "Vehicle/3224_0x401f.webp",
        "Vehicle/3228_0x440f.webp",
        "Vehicle/3231_0x440f.webp",
        "Vehicle/3474_0x4000.webp",
        "Vehicle/3475_0x4000.webp",
        "Vehicle/3476_0x4000.webp",
        "Vehicle/3484_0x4000.webp",
        "Vehicle/3485_0x4000.webp",
        "Vehicle/3486_0x4000.webp",
        "Vehicle/3494_0x4000.webp",
        "Vehicle/3495_0x4000.webp",
        "Vehicle/3496_0x4000.webp",
        "Skylander/4500_0x5000.webp",
        "Skylander/4501_0x5000.webp",
        "Skylander/4502_0x5000.webp",
        "Skylander/4503_0x5000.webp",
        "CreationCrystal/660_0x5001.webp",
        "CreationCrystal/660_0x5002.webp",
        "CreationCrystal/660_0x5003.webp",
        "CreationCrystal/661_0x5004.webp",
        "CreationCrystal/661_0x5005.webp",
        "CreationCrystal/661_0x5006.webp",
        "CreationCrystal/661_0x5007.webp",
    ];

    private static readonly HashSet<string> FiguresWithIdenticalLook =
    [
        "Item/235_0x5017.webp",
        "Item/235_0x5019.webp",
    ];

    private static readonly IReadOnlyList<SkyObjectEntry> Entries =
    [
        .. SkyFileTestHelper.CreateRepository().Games.SelectMany(game => new IEnumerable<SkyObjectEntry>[]
        {
            game.Skylanders,
            game.Items,
            game.Traps,
            game.Vehicles,
            game.CreationCrystals,
        }).SelectMany(entries => entries),
    ];

    [Fact]
    public void SharedIds_ResolveToTheOnlyNonPhysicalFigure()
    {
        var repository = SkyFileTestHelper.CreateRepository();
        var figuresBySharedId = Entries.GroupBy(e => (e.Id, e.VariantId)).Where(g => g.Count() > 1);

        Assert.All(figuresBySharedId, figures =>
        {
            var expected = Assert.Single(figures, f => f.Existence is not SkyExistence.Physical);
            var resolved = repository.FindEntry((ushort)figures.Key.Id!, Convert.ToUInt16(figures.Key.VariantId, 16));

            Assert.Equal(expected.DisplayName, resolved?.DisplayName);
        });
    }

    [Fact]
    public void HeroicChallenges_UseEveryKnownBitOnce()
    {
        var bits = SkyFileTestHelper.CreateRepository().Games
            .SelectMany(g => g.HeroicChallenges)
            .Select(c => c.Bit)
            .OrderBy(bit => bit);

        Assert.Equal([.. Enumerable.Range(0, 40), .. Enumerable.Range(46, 10)], bits);
    }

    [Fact]
    public void FiguresOfTheGames_HaveArtwork()
    {
        var missing = Entries
            .Where(entry => entry.Existence is not (SkyExistence.Physical or SkyExistence.Placeholder))
            .Select(entry => entry.IconPath)
            .Where(name => !File.Exists(GetArtworkPath(name)))
            .ToHashSet();

        Assert.Equal(FiguresWithoutArtwork, missing);
    }

    [Fact]
    public void Figures_DoNotShareArtwork()
    {
        var shared = Entries
            .Select(entry => entry.IconPath)
            .Distinct()
            .Where(name => File.Exists(GetArtworkPath(name)))
            .Except(FiguresWithIdenticalLook)
            .GroupBy(GetArtworkHash)
            .Where(figures => figures.Count() > 1)
            .Select(figures => string.Join(" / ", figures));

        Assert.Empty(shared);
    }

    [Fact]
    public void Hats_HaveDifferentNames()
    {
        var names = SkyFileTestHelper.CreateRepository().GetHats().Select(hat => hat.DisplayName).ToList();

        Assert.Equal(names.Count, names.Distinct().Count());
    }

    [Fact]
    public void VehicleMods_ComeInFours()
        => Assert.All(Entries.OfType<VehicleEntry>().Select(vehicle => vehicle.Mods).OfType<VehicleMods>(), mods =>
        {
            Assert.Equal(4, mods.Performance.Distinct().Count());
            Assert.Equal(4, mods.Specialty.Distinct().Count());
            Assert.Equal(4, mods.Horn.Distinct().Count());
        });

    [Fact]
    public void VariantsOfAVehicle_HaveTheSameMods()
    {
        var modsByVehicle = Entries.OfType<VehicleEntry>().Where(vehicle => vehicle.Mods is not null).GroupBy(vehicle => vehicle.Id);

        Assert.All(modsByVehicle, vehicles => Assert.Single(vehicles
            .Select(vehicle => string.Join('|', [.. vehicle.Mods!.Performance, .. vehicle.Mods.Specialty, .. vehicle.Mods.Horn])).Distinct()));
    }

    [Theory]
    [InlineData(SkylanderGame.Giants, 48)]
    [InlineData(SkylanderGame.SwapForce, 80)]
    public void Quests_BelongToEverySkylanderOfTheGameAndTheEarlierOnes(SkylanderGame game, int individualQuests)
    {
        var repository = SkyFileTestHelper.CreateRepository();
        var skylanders = Entries.OfType<SkylanderEntry>().Where(entry => entry.Game <= game && entry.Existence is not SkyExistence.Placeholder);

        Assert.All(skylanders, skylander =>
        {
            var hasQuests = skylander.SubType is not SkylanderSubType.Sidekick && skylander.BaseName?.EndsWith("(Bottom)", StringComparison.Ordinal) is not true;
            Assert.Equal(hasQuests ? 9 : 0, repository.GetQuests(game, skylander).Count);
        });

        var quests = repository.Games.Single(data => data.Game == game).Quests!;
        Assert.Equal(individualQuests, quests.Individual.Count);
        Assert.All(quests.Elemental.GroupBy(quest => quest.Element), element => Assert.Equal(2, element.Count()));
        Assert.All([.. quests.Shared, .. quests.Elemental, .. quests.Individual], quest =>
        {
            Assert.InRange(quest.Goal * quest.Scale, 1, ushort.MaxValue);
            Assert.False(string.IsNullOrWhiteSpace(quest.DisplayName) || string.IsNullOrWhiteSpace(quest.Description));
        });
    }

    [Fact]
    public void Quests_AreTheSameForEveryVersionOfASkylander()
    {
        var repository = SkyFileTestHelper.CreateRepository();

        Assert.Equal(9, repository.GetQuests(SkylanderGame.Giants, repository.FindEntry(31, 0x4810)!).Count);
        Assert.Equal("Full Charge", repository.GetQuests(SkylanderGame.SwapForce, repository.FindEntry(28)!)[^1].DisplayName);
    }

    [Fact]
    public void Upgrades_AreKnownForEveryFigure()
    {
        var repository = SkyFileTestHelper.CreateRepository();

        Assert.All(Entries.OfType<SkylanderEntry>().Where(entry => entry.Existence is SkyExistence.Normal), entry =>
        {
            var upgrades = repository.FindUpgrades(entry);
            Assert.NotNull(upgrades);

            var (baseCount, pathLength) = entry.SubType is SkylanderSubType.Swappable ? (3, 2) : (4, 3);
            Assert.Equal((baseCount, pathLength, pathLength), (upgrades.Base.Count, upgrades.PathA.Upgrades.Count, upgrades.PathB.Upgrades.Count));
            Assert.Equal(entry.Game is SkylanderGame.Imaginators, upgrades.SkyChi is not null);
        });
    }

    [Fact]
    public void Upgrades_HaveNamesOfTheirOwn()
    {
        var upgrades = SkyFileTestHelper.CreateRepository().Games.SelectMany(game => game.Upgrades).ToList();

        Assert.Distinct(upgrades.SelectMany(skylander => skylander.Ids));
        Assert.All(upgrades, skylander =>
        {
            string[] names = [.. GetUpgrades(skylander).Select(upgrade => upgrade.DisplayName)];
            Assert.Distinct(names);
            Assert.NotEqual(skylander.PathA.DisplayName, skylander.PathB.DisplayName);
            Assert.All([.. names, skylander.PathA.DisplayName, skylander.PathB.DisplayName], name => Assert.Matches(@"^\S(.*\S)?$", name));
        });
    }

    [Fact]
    public void Upgrades_HaveADescriptionWithoutTheButtonSignsOfTheGames()
    {
        var games = SkyFileTestHelper.CreateRepository().Games;
        var upgrades = games.SelectMany(game => game.Upgrades).ToList();
        string[] descriptions =
        [
            .. upgrades.SelectMany(GetUpgrades).Select(upgrade => upgrade.Description),
            .. upgrades.SelectMany(skylander => new[] { skylander.PathA.Description, skylander.PathB.Description }),
            .. games.SelectMany(game => game.WowPows).Select(wowPow => wowPow.Description),
        ];

        Assert.All(descriptions, description =>
        {
            Assert.Matches(@"^[\w'""].*[.!?]$", description);
            Assert.DoesNotMatch(@"[][{}<>`^~|_]|\s\s", description);
        });
    }

    [Fact]
    public void WowPows_BelongToEveryNewPoseExceptEonsElite()
    {
        var repository = SkyFileTestHelper.CreateRepository();
        var newPoses = Entries.OfType<SkylanderEntry>().Where(entry => entry.IsReposed).ToLookup(repository.FindWowPow);

        Assert.All(newPoses[null], entry => Assert.True(entry.Variants.Contains("Eon's Elite") || entry.Existence is SkyExistence.Prototype));
        Assert.All(repository.Games.SelectMany(game => game.WowPows), wowPow => Assert.NotEmpty(newPoses[wowPow]));
        Assert.All(newPoses.SelectMany(entries => entries), entry => Assert.Equal(entry.VariantNumber >> 12, (int)entry.Game!));
    }

    [Fact]
    public void BattleClasses_HaveWeaponsAndPowersOfTheirOwn()
    {
        var classes = SkyFileTestHelper.CreateRepository().GetBattleClasses().Where(battleClass => battleClass.Weapons.Count > 0).ToList();

        Assert.Equal(10, classes.Count);
        Assert.All(classes, battleClass =>
        {
            var weapons = battleClass.Weapons.Select(weapon => weapon.Id).ToList();
            Assert.All(weapons, weapon => Assert.Equal(battleClass.Id, (weapon / 100) + 1));
            Assert.Contains(battleClass.StartWeapon, weapons);
            Assert.True(battleClass.StartSecondaryWeapon is not { } second || weapons.Contains(second));
            Assert.Contains(battleClass.StartWeaponPower, battleClass.WeaponPowers.Select(power => power.Id));
            Assert.Contains(battleClass.StartSecretTechnique, battleClass.SecretTechniques.Select(power => power.Id));
        });
        AssertCanBeStored(CyosField.Weapon, [.. classes.SelectMany(battleClass => battleClass.Weapons)]);
        AssertCanBeStored(CyosField.WeaponPower, [.. classes.SelectMany(battleClass => battleClass.WeaponPowers)]);
        AssertCanBeStored(CyosField.SecretTechnique, [.. classes.SelectMany(battleClass => battleClass.SecretTechniques)]);
    }

    [Fact]
    public void ImaginatorParts_CanBeStoredAndHaveNames()
    {
        var parts = SkyFileTestHelper.CreateRepository().GetImaginatorParts();

        AssertCanBeStored(CyosField.Head, parts.Heads);
        AssertCanBeStored(CyosField.Eyes, parts.Eyes);
        AssertCanBeStored(CyosField.Ears, parts.Ears);
        AssertCanBeStored(CyosField.Chest, parts.Chests);
        AssertCanBeStored(CyosField.Arms, parts.Arms);
        AssertCanBeStored(CyosField.Legs, parts.Legs);
        AssertCanBeStored(CyosField.Tail, parts.Tails);
        AssertCanBeStored(CyosField.Headgear, parts.Headgear);
        AssertCanBeStored(CyosField.Backpack, parts.Backpacks);
        AssertCanBeStored(CyosField.ShoulderGuards, parts.ShoulderGuards);
        AssertCanBeStored(CyosField.ArmGuards, parts.ArmGuards);
        AssertCanBeStored(CyosField.LegGuards, parts.LegGuards);
        AssertCanBeStored(CyosField.Aura, parts.Auras);
        AssertCanBeStored(CyosField.CatchphraseStart, parts.CatchphraseStarts);
        AssertCanBeStored(CyosField.CatchphraseEnd, parts.CatchphraseEnds);
        AssertCanBeStored(CyosField.Voice, parts.Voices);
        AssertCanBeStored(CyosField.VoiceEffect, parts.VoiceEffects);
        AssertCanBeStored(CyosField.SoundEffects, parts.SoundEffects);
        AssertCanBeStored(CyosField.Music, parts.Music);
        AssertCanBeStored(CyosField.ElementalPower, [.. parts.ElementalPowers.Select(power => new NamedCatalogEntry { Id = power.Id, DisplayName = power.DisplayName })]);
        Assert.All(parts.ElementalPowers.CountBy(power => power.Element), powers => Assert.Equal(8, powers.Value));
        Assert.Equal(67, parts.Colors.Distinct().Count());
        Assert.All(parts.Colors, color => Assert.Matches("^#[0-9A-F]{6}$", color));
    }

    private static IEnumerable<UpgradeEntry> GetUpgrades(SkylanderUpgrades skylander)
        => [.. skylander.Base, .. skylander.PathA.Upgrades, .. skylander.PathB.Upgrades, .. new[] { skylander.SoulGem, skylander.SkyChi }.OfType<UpgradeEntry>()];

    private static void AssertCanBeStored(CyosField field, IReadOnlyCollection<NamedCatalogEntry> parts)
    {
        Assert.NotEmpty(parts);
        Assert.All(parts, part => Assert.InRange(part.Id, 0, CyosAppearance.GetUnsetValue(field) - 1));
        Assert.All(parts, part => Assert.False(string.IsNullOrWhiteSpace(part.DisplayName)));
        Assert.Equal(parts.Count, parts.DistinctBy(part => part.Id).Count());
        Assert.Equal(parts.Count, parts.DistinctBy(part => part.DisplayName).Count());
    }

    private static string GetArtworkHash(string name) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(GetArtworkPath(name))));

    private static string GetArtworkPath(string name)
        => Path.Combine(GetTestDirectory(), "..", "SkylanderTools.Common.Avalonia.Assets", "Assets", "SkyAssets", name);

    private static string GetTestDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
