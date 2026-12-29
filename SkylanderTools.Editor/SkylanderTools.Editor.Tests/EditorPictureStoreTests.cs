using System.Security.Cryptography;

using Avalonia.Headless.XUnit;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Editor.Assets;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

/// <summary>The pictures fit the catalog: none is missing, left over or stored twice.</summary>
public sealed class EditorPictureStoreTests
{
    private const string PicturesUri = "avares://SkylanderTools.Editor.Assets/Assets/SkyAssets/";
    private const string SharedPicturesUri = "avares://SkylanderTools.Common.Avalonia.Assets/Assets/SkyAssets/";

    private static readonly string[] UpgradesThatShareAPictureInTheGames = ["Upgrades/1005_4B.webp", "Upgrades/519_5B.webp", "Upgrades/9_WowPow_TrapTeam.webp"];
    private static readonly string[] WeaponsThatShareAPictureInTheGame = ["ImaginatorParts/Weapon_703.webp", "ImaginatorParts/Weapon_706.webp", "ImaginatorParts/Weapon_735.webp"];

    private readonly EditorPictureStore _pictures = new();
    private readonly ISkylanderRepository _repository = TestFigures.Repository;
    private readonly FigureCatalogService _catalog;

    public EditorPictureStoreTests() => _catalog = new FigureCatalogService(_repository, new SkyAssetService(_pictures), new FakeAppearanceService());

    [AvaloniaFact]
    public void EveryHat_HasItsPicture()
        => AssertHaveTheirPictures("Hat", _repository.GetHats().Select(hat => $"Hat/{hat.Id}.webp").Prepend("Hat/0.webp"));

    [AvaloniaFact]
    public void OriginalHats_AreOlderPicturesOfHatsThatWereRedesigned()
    {
        var originals = GetNames("Hat/Original");

        Assert.NotEmpty(originals);
        Assert.All(originals, name => Assert.True(_pictures.Contains(name.Replace("Original/", string.Empty, StringComparison.Ordinal))));
        AssertNoneIsStoredTwice([.. originals, .. GetNames("Hat")]);
    }

    [AvaloniaFact]
    public void EveryVehicleMod_HasItsPicture()
    {
        var vehicles = _repository.Games.SelectMany(game => game.Vehicles).Where(vehicle => vehicle.Mods is not null).Select(vehicle => vehicle.Id).Distinct();
        var mods = Enumerable.Range(0, 4).SelectMany(mod => vehicles
            .SelectMany(id => new[] { $"VehicleMods/{id}_Performance_{mod}.webp", $"VehicleMods/{id}_Specialty_{mod}.webp" })
            .Append($"VehicleMods/Horn_{mod}.webp"));

        AssertHaveTheirPictures("VehicleMods", mods);
    }

    [AvaloniaFact]
    public void EveryUpgradeExceptOneOfAPrototype_HasItsPicture()
    {
        var trees = _repository.Games.SelectMany(game => game.Skylanders).Where(skylander => _repository.FindUpgrades(skylander) is not null).Select(_catalog.GetUpgradeTree);
        var upgrades = trees.SelectMany(GetUpgrades).Distinct().ToLookup(upgrade => upgrade.Picture is not null);

        Assert.Equal("Star Struck!", Assert.Single(upgrades[false]).Name);
        AssertHaveTheirPictures("Upgrades", upgrades[true].Select(upgrade => upgrade.Picture!), UpgradesThatShareAPictureInTheGames);
    }

    [AvaloniaFact]
    public void EveryImaginatorPartExceptThePlaceholdersOfTheGame_HasItsPicture()
    {
        var classes = _catalog.GetBattleClasses();
        var appearances = classes.Select(battleClass => (Class: battleClass.Id, Element: SkylanderElement.Fire)).Concat(Enum.GetValues<SkylanderElement>().Select(element => (Class: 1, Element: element)));
        var options = appearances
            .SelectMany(appearance => new AppearanceViewModel(new CyosAppearance { BattleClass = appearance.Class }, appearance.Element, _catalog).Groups)
            .SelectMany(group => group.Items).OfType<AppearancePartViewModel>().Where(part => part.HasPictures)
            .SelectMany(part => part.Selector.Options).Concat(classes).ToLookup(option => option.Picture is not null);

        Assert.Equal(["Ear Cages", "Headgear Cage - Front", "Headgear Cage - Top", "Not set"], options[false].Select(option => option.Name).Distinct().Order());
        AssertHaveTheirPictures("ImaginatorParts", options[true].Select(option => option.Picture!).Distinct(), WeaponsThatShareAPictureInTheGame);
    }

    [AvaloniaFact]
    public void EverySwapForceHalf_HasItsPictures()
    {
        var assets = new SkyAssetService(_pictures);
        var halves = _repository.Games.SelectMany(game => game.Skylanders).Where(entry => entry is { Half: not null, Existence: not SkyExistence.Placeholder }).ToLookup(entry => entry.Half);
        IEnumerable<SwapForceFigure> figures =
        [
            .. halves[SwapForceHalf.Top].Select(top => new SwapForceFigure(top, null)),
            .. halves[SwapForceHalf.Bottom].Select(bottom => new SwapForceFigure(null, bottom)),
        ];

        var layers = figures.SelectMany(figure => assets.GetSwapForcePicture(figure).Split(PictureCache.LayerSeparator)).Distinct();

        AssertAreThePictures(layers, GetNames("SwapForce", SharedPicturesUri));
    }

    private static IEnumerable<UpgradeInfo> GetUpgrades(UpgradeTree tree)
        => new[] { tree.SoulGem, tree.WowPow, tree.SkyChi }.OfType<UpgradeInfo>().Concat(tree.Base).Concat(tree.PathA.Upgrades).Concat(tree.PathB.Upgrades);

    private void AssertHaveTheirPictures(string folder, IEnumerable<string> expectedNames, params string[] sharedPictures)
        => AssertAreThePictures(expectedNames, GetNames(folder), sharedPictures);

    private void AssertAreThePictures(IEnumerable<string> expectedNames, IReadOnlyList<string> names, params string[] sharedPictures)
    {
        Assert.Equal(expectedNames.Order(StringComparer.Ordinal), names);
        AssertNoneIsStoredTwice([.. names.Except(sharedPictures)]);
    }

    private void AssertNoneIsStoredTwice(IReadOnlyList<string> names) => Assert.Distinct(names.Select(GetHash));

    private static IReadOnlyList<string> GetNames(string folder, string picturesUri = PicturesUri) =>
    [
        .. AssetLoader.GetAssets(new Uri(picturesUri + folder), baseUri: null)
            .Select(uri => uri.AbsoluteUri[picturesUri.Length..])
            .Where(name => name.LastIndexOf('/') == folder.Length)
            .Order(StringComparer.Ordinal),
    ];

    private string GetHash(string name)
    {
        using var picture = _pictures.OpenAsync(name).AsTask().GetAwaiter().GetResult();
        return Convert.ToHexString(SHA256.HashData(picture));
    }
}
