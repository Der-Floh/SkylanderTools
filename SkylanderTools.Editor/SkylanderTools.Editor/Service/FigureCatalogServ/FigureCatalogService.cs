using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Extensions;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <inheritdoc cref="IFigureCatalogService"/>
/// <summary>Creates the service over the catalog and the shared artwork.</summary>
/// <param name="repository">The catalog.</param>
/// <param name="assetService">Finds the pictures.</param>
/// <param name="appearance">Tells which design of the hats the user wants to see.</param>
public sealed class FigureCatalogService(ISkylanderRepository repository, ISkyAssetService assetService, IAppearanceService appearance) : IFigureCatalogService
{
    private const string NotAvailable = "N/A";

    private static readonly UpgradeTree NumberedUpgrades = new(
        [new("Upgrade 1"), new("Upgrade 2"), new("Upgrade 3"), new("Upgrade 4")],
        new("Path A", [new("Upgrade 5"), new("Upgrade 6"), new("Upgrade 7")]),
        new("Path B", [new("Upgrade 5"), new("Upgrade 6"), new("Upgrade 7")]),
        new("Soul Gem"));

    /// <inheritdoc/>
    public FigureInfo GetInfo(SkyFile file) => GetInfo(file.Entry, file.CharacterId, !file.IsChecksumValid);

    /// <inheritdoc/>
    public FigureInfo GetInfo(SkyObjectEntry entry) => GetInfo(entry, entry.Id, isCorrupted: false);

    /// <inheritdoc/>
    public FigureInfo GetInfo(SwapForceFigure figure, bool isCorrupted)
    {
        var main = figure.Top ?? figure.Bottom;
        return new FigureInfo(
            Name: figure.Name ?? NotAvailable,
            Picture: assetService.GetSwapForcePicture(figure),
            Element: main?.Element,
            ElementText: string.Join(" and ", figure.Elements),
            ElementSymbol: GetElementSymbol(main),
            TypeName: GetTypeName(main?.Type),
            TypeSymbol: assetService.GetTypeSymbol(SkyObjectType.Skylander),
            Series: GetSeries(main),
            Variant: NotAvailable,
            IsCorrupted: isCorrupted);
    }

    /// <inheritdoc/>
    public SwapForceHalfInfo GetHalfInfo(SkylanderEntry half) => new(
        half.Half!.Value,
        half.WholeName ?? NotAvailable,
        assetService.GetHalfPicture(half),
        half.Element?.ToString() ?? NotAvailable,
        GetElementSymbol(half),
        half.SwapSkill?.ToString());

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetHats(SkylanderGame? upToGame = null)
        => [CreateOption(0, "No Hat", GetHatPicture), .. repository.GetHats(upToGame)
            .Select(hat => CreateOption(hat.Id, hat.DisplayName, GetHatPicture) with { Game = hat.Game })];

    /// <inheritdoc/>
    public string GetGameSymbol(SkylanderGame game) => assetService.GetGameSymbol(game);

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetTrinkets()
        => CreateOptions(repository.GetTrinkets(), assetService.GetTrinketPicture);

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetVillains()
        => [new FigureOption(0, "None"), .. repository.GetVillains()
            .Select(villain => CreateOption(villain.Id, villain.DisplayName, assetService.GetVillainPicture))
            .OrderBy(villain => villain.Name, StringComparer.OrdinalIgnoreCase)];

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetBattleClasses()
        => [.. repository.GetBattleClasses().Select(battleClass => CreatePartOption(CyosField.BattleClass, battleClass.Id, battleClass.DisplayName))];

    /// <inheritdoc/>
    public BattleClassEntry? FindBattleClass(int id) => repository.GetBattleClasses().FirstOrDefault(battleClass => battleClass.Id == id);

    /// <inheritdoc/>
    public BattleClassOptions GetBattleClassOptions(int id)
        => FindBattleClass(id) is { } battleClass
            ? new BattleClassOptions(
                CreateSortedPartOptions(CyosField.Weapon, battleClass.Weapons),
                CreatePartOptions(CyosField.WeaponPower, battleClass.WeaponPowers),
                CreatePartOptions(CyosField.SecretTechnique, battleClass.SecretTechniques))
            : new BattleClassOptions([], [], []);

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetElementalPowers(SkylanderElement? element)
        => [.. repository.GetImaginatorParts().ElementalPowers.Where(power => power.Element == element).Select(power => CreatePartOption(CyosField.ElementalPower, power.Id, power.DisplayName))];

    /// <inheritdoc/>
    public ImaginatorOptions GetImaginatorOptions()
    {
        var parts = repository.GetImaginatorParts();
        return new ImaginatorOptions(
            CreateSortedPartOptions(CyosField.Head, parts.Heads),
            CreateSortedPartOptions(CyosField.Eyes, parts.Eyes),
            CreateSortedPartOptions(CyosField.Ears, parts.Ears),
            CreateSortedPartOptions(CyosField.Chest, parts.Chests),
            CreateSortedPartOptions(CyosField.Arms, parts.Arms),
            CreateSortedPartOptions(CyosField.Legs, parts.Legs),
            CreateSortedPartOptions(CyosField.Tail, parts.Tails),
            CreateSortedPartOptions(CyosField.Headgear, parts.Headgear),
            CreateSortedPartOptions(CyosField.Backpack, parts.Backpacks),
            CreateSortedPartOptions(CyosField.ShoulderGuards, parts.ShoulderGuards),
            CreateSortedPartOptions(CyosField.ArmGuards, parts.ArmGuards),
            CreateSortedPartOptions(CyosField.LegGuards, parts.LegGuards),
            CreateSortedPartOptions(CyosField.Aura, parts.Auras),
            CreateSortedPartOptions(CyosField.CatchphraseStart, parts.CatchphraseStarts),
            CreateSortedPartOptions(CyosField.CatchphraseEnd, parts.CatchphraseEnds),
            CreateSortedPartOptions(CyosField.Voice, parts.Voices),
            CreateSortedPartOptions(CyosField.VoiceEffect, parts.VoiceEffects),
            CreateSortedPartOptions(CyosField.SoundEffects, parts.SoundEffects),
            CreateSortedPartOptions(CyosField.Music, parts.Music),
            [new FigureOption(0, "Default colour"), .. parts.Colors.Select((color, index) => new FigureOption(index + 1, $"Colour {index + 1}", Color: color))]);
    }

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetImaginatorElements()
        => [.. Enum.GetValues<ImaginatorElement>().Select(element => new FigureOption((int)element, element.ToString()))];

    /// <inheritdoc/>
    public VehicleOptions GetVehicleOptions()
    {
        var cosmetics = repository.GetVehicleCosmetics();
        return new VehicleOptions(
            CreateOptions(cosmetics.Decoration),
            CreateOptions(cosmetics.Topper),
            CreateOptions(cosmetics.Neon),
            CreateOptions(cosmetics.Shout));
    }

    /// <inheritdoc/>
    public VehicleModOptions? GetVehicleMods(SkyObjectEntry? entry)
        => entry is VehicleEntry { Id: { } id, Mods: { } mods }
            ? new VehicleModOptions(
                CreateModOptions(mods.Performance, mod => assetService.GetPerformanceModPicture(id, mod)),
                CreateModOptions(mods.Specialty, mod => assetService.GetSpecialtyModPicture(id, mod)),
                [.. mods.Horn.Select((name, horn) => CreateOption(horn, name, assetService.GetHornPicture))])
            : null;

    /// <inheritdoc/>
    public IReadOnlyList<HeroicChallengeInfo> GetHeroicChallenges()
        => [.. repository.GetHeroicChallenges().Select(challenge => new HeroicChallengeInfo(
            challenge.ToString(),
            assetService.GetFigurePicture(repository.FindEntry((ushort)challenge.Id)),
            challenge.Bit))];

    /// <inheritdoc/>
    public IReadOnlyList<QuestEntry> GetQuests(SkylanderGame game, SkyObjectEntry? entry) => entry is null ? [] : repository.GetQuests(game, entry);

    /// <inheritdoc/>
    public UpgradeTree GetUpgradeTree(SkyObjectEntry? entry)
    {
        if (entry is not SkylanderEntry skylander || repository.FindUpgrades(skylander) is not { } upgrades)
            return NumberedUpgrades;

        var firstOfPath = upgrades.Base.Count + 1;
        return new UpgradeTree(
            [.. upgrades.Base.Select((upgrade, index) => CreateUpgrade(upgrade, $"{index + 1}"))],
            CreatePath(upgrades.PathA, "A"),
            CreatePath(upgrades.PathB, "B"),
            CreateUpgrade(upgrades.SoulGem, $"{firstOfPath + upgrades.PathA.Upgrades.Count}"),
            repository.FindWowPow(skylander) is { } wowPow ? new(wowPow.DisplayName, wowPow.Description, GetPicture($"WowPow_{skylander.Game}")) : null,
            upgrades.SkyChi is { } skyChi ? CreateUpgrade(skyChi, "SkyChi") : null);

        UpgradePathInfo CreatePath(UpgradePath path, string letter)
            => new(path.DisplayName, [.. path.Upgrades.Select((upgrade, index) => CreateUpgrade(upgrade, $"{firstOfPath + index}{letter}"))], path.Description);

        UpgradeInfo CreateUpgrade(UpgradeEntry upgrade, string place) => new(upgrade.DisplayName, upgrade.Description, GetPicture(place));

        string? GetPicture(string place) => assetService.GetUpgradePicture(upgrades.Ids[0], place);
    }

    private FigureInfo GetInfo(SkyObjectEntry? entry, int? characterId, bool isCorrupted) => new(
        Name: entry?.DisplayName ?? $"Unknown (ID {characterId})",
        Picture: assetService.GetFigurePicture(entry),
        Element: entry?.Element,
        ElementText: entry?.Element?.ToString(),
        ElementSymbol: GetElementSymbol(entry),
        TypeName: GetTypeName(entry?.Type),
        TypeSymbol: entry is null ? null : assetService.GetTypeSymbol(entry.Type),
        Series: GetSeries(entry),
        Variant: entry?.Variants is { Count: > 0 } variants ? string.Join(", ", variants) : "None",
        IsCorrupted: isCorrupted);

    private string? GetElementSymbol(SkyObjectEntry? entry) => entry?.Element is { } element ? assetService.GetElementSymbol(element) : null;

    private static string GetSeries(SkyObjectEntry? entry) => entry?.Game is { } game ? $"Skylanders {game.Title}" : NotAvailable;

    private static string GetTypeName(SkyObjectType? type) => type switch
    {
        SkyObjectType.CreationCrystal => "Crystal",
        { } known => known.ToString(),
        null => "Figure",
    };

    private string? GetHatPicture(int hatId) => assetService.GetHatPicture(hatId, appearance.HatDesign);

    private static IReadOnlyList<FigureOption> CreateModOptions(IReadOnlyList<string> names, Func<int, string?> findPicture)
        => [.. names.Select((name, mod) => CreateOption(mod, name, findPicture) with { Note = GetModNote(mod, names.Count) })];

    private static string? GetModNote(int mod, int count) => mod == 0 ? "Starter" : mod == count - 1 ? "SuperCharged" : null;

    private static IReadOnlyList<FigureOption> CreateOptions(IEnumerable<NamedCatalogEntry> entries, Func<int, string?>? findPicture = null)
        => [.. entries.Select(entry => CreateOption(entry.Id, entry.DisplayName, findPicture))];

    private IReadOnlyList<FigureOption> CreateSortedPartOptions(CyosField part, IEnumerable<NamedCatalogEntry> entries)
        => CreatePartOptions(part, entries.OrderByDescending(entry => IsNothingSpecial(entry.DisplayName)).ThenBy(entry => entry.DisplayName, StringComparer.OrdinalIgnoreCase));

    private IReadOnlyList<FigureOption> CreatePartOptions(CyosField part, IEnumerable<NamedCatalogEntry> entries)
        => [.. entries.Select(entry => CreatePartOption(part, entry.Id, entry.DisplayName))];

    private FigureOption CreatePartOption(CyosField part, int? id, string? name)
        => CreateOption(id, name, value => assetService.GetImaginatorPartPicture(part, IsNothingSpecial(name) ? null : value));

    private static bool IsNothingSpecial(string? name) => name is "None" or "Default";

    private static FigureOption CreateOption(int? id, string? name, Func<int, string?>? findPicture = null)
        => new(id ?? 0, name ?? $"#{id}", findPicture?.Invoke(id ?? 0));
}
