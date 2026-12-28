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
    private const string EonsEliteTag = "Eon's Elite";
    private const ushort WowPowFlag = 0x0800;
    private const int PathLength = 3;
    private const int SwapForceHalfPathLength = 2;

    /// <inheritdoc/>
    public FigureInfo GetInfo(SkyFile file)
    {
        var entry = file.Entry;
        return new FigureInfo(
            Name: entry?.DisplayName ?? $"Unknown (ID {file.CharacterId})",
            Picture: assetService.GetFigurePicture(entry),
            Element: entry?.Element,
            ElementSymbol: entry?.Element is { } element ? assetService.GetElementSymbol(element) : null,
            TypeName: GetTypeName(entry?.Type),
            TypeSymbol: entry is null ? null : assetService.GetTypeSymbol(entry.Type),
            Series: entry?.Game is { } game ? $"Skylanders {game.Title}" : NotAvailable,
            Variant: entry?.Variants is { Count: > 0 } variants ? string.Join(", ", variants) : "None",
            IsCorrupted: !file.IsChecksumValid);
    }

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
        => [.. repository.GetBattleClasses().Select(battleClass => CreateOption(battleClass.Id, battleClass.DisplayName))];

    /// <inheritdoc/>
    public BattleClassEntry? FindBattleClass(int id) => repository.GetBattleClasses().FirstOrDefault(battleClass => battleClass.Id == id);

    /// <inheritdoc/>
    public BattleClassOptions GetBattleClassOptions(int id)
        => FindBattleClass(id) is { } battleClass
            ? new BattleClassOptions(CreateSortedOptions(battleClass.Weapons), CreateOptions(battleClass.WeaponPowers), CreateOptions(battleClass.SecretTechniques))
            : new BattleClassOptions([], [], []);

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetElementalPowers(SkylanderElement? element)
        => [.. repository.GetImaginatorParts().ElementalPowers.Where(power => power.Element == element).Select(power => CreateOption(power.Id, power.DisplayName))];

    /// <inheritdoc/>
    public ImaginatorOptions GetImaginatorOptions()
    {
        var parts = repository.GetImaginatorParts();
        return new ImaginatorOptions(
            CreateSortedOptions(parts.Heads),
            CreateSortedOptions(parts.Eyes),
            CreateSortedOptions(parts.Ears),
            CreateSortedOptions(parts.Chests),
            CreateSortedOptions(parts.Arms),
            CreateSortedOptions(parts.Legs),
            CreateSortedOptions(parts.Tails),
            CreateSortedOptions(parts.Headgear),
            CreateSortedOptions(parts.Backpacks),
            CreateSortedOptions(parts.ShoulderGuards),
            CreateSortedOptions(parts.ArmGuards),
            CreateSortedOptions(parts.LegGuards),
            CreateSortedOptions(parts.Auras),
            CreateSortedOptions(parts.CatchphraseStarts),
            CreateSortedOptions(parts.CatchphraseEnds),
            CreateSortedOptions(parts.Voices),
            CreateSortedOptions(parts.VoiceEffects),
            CreateSortedOptions(parts.SoundEffects),
            CreateSortedOptions(parts.Music),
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
    public string GetElementSymbol(SkylanderElement element) => assetService.GetElementSymbol(element);

    /// <inheritdoc/>
    public UpgradeTreeShape GetUpgradeTreeShape(SkyObjectEntry? entry) => entry switch
    {
        SkylanderEntry { SubType: SkylanderSubType.Sensei or SkylanderSubType.Villain }
            => new UpgradeTreeShape(PathLength, ExtraAbility.SkyChi),
        SkylanderEntry { SubType: SkylanderSubType.Swappable }
            => new UpgradeTreeShape(SwapForceHalfPathLength, null),
        _ => new UpgradeTreeShape(PathLength, HasWowPow(entry) ? ExtraAbility.WowPow : null),
    };

    private static string GetTypeName(SkyObjectType? type) => type switch
    {
        SkyObjectType.CreationCrystal => "Crystal",
        { } known => known.ToString(),
        null => "Figure",
    };

    // The figures of Eon's Elite have the flag as well, but the games hold no Wow Pow for them.
    private static bool HasWowPow(SkyObjectEntry? entry)
        => entry is { VariantNumber: { } variant } && (variant & WowPowFlag) != 0 && !entry.Variants.Contains(EonsEliteTag);

    private string? GetHatPicture(int hatId) => assetService.GetHatPicture(hatId, appearance.HatDesign);

    private static IReadOnlyList<FigureOption> CreateModOptions(IReadOnlyList<string> names, Func<int, string?> findPicture)
        => [.. names.Select((name, mod) => CreateOption(mod, name, findPicture) with { Note = GetModNote(mod, names.Count) })];

    private static string? GetModNote(int mod, int count) => mod == 0 ? "Starter" : mod == count - 1 ? "SuperCharged" : null;

    private static IReadOnlyList<FigureOption> CreateOptions(IEnumerable<NamedCatalogEntry> entries, Func<int, string?>? findPicture = null)
        => [.. entries.Select(entry => CreateOption(entry.Id, entry.DisplayName, findPicture))];

    // Parts that stand for nothing special come first.
    private static IReadOnlyList<FigureOption> CreateSortedOptions(IEnumerable<NamedCatalogEntry> entries)
        => [.. CreateOptions(entries).OrderBy(option => option.Name is not ("None" or "Default")).ThenBy(option => option.Name, StringComparer.OrdinalIgnoreCase)];

    private static FigureOption CreateOption(int? id, string? name, Func<int, string?>? findPicture = null)
        => new(id ?? 0, name ?? $"#{id}", findPicture?.Invoke(id ?? 0));
}
