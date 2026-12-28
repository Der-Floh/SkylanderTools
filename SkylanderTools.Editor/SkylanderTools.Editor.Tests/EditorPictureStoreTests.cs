using System.Security.Cryptography;

using Avalonia.Headless.XUnit;
using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Editor.Assets;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Tests.Fakes;

using Xunit;

namespace SkylanderTools.Editor.Tests;

/// <summary>The pictures fit the catalog: none is missing, left over or stored twice.</summary>
public sealed class EditorPictureStoreTests
{
    private const string PicturesUri = "avares://SkylanderTools.Editor.Assets/Assets/SkyAssets/";

    private static readonly string[] UpgradesThatShareAPictureInTheGames = ["Upgrades/1005_4B.webp", "Upgrades/519_5B.webp", "Upgrades/9_WowPow_TrapTeam.webp"];

    private readonly EditorPictureStore _pictures = new();
    private readonly ISkylanderRepository _repository = TestFigures.Repository;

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
        var catalog = new FigureCatalogService(_repository, new SkyAssetService(_pictures), new FakeAppearanceService());
        var trees = _repository.Games.SelectMany(game => game.Skylanders).Where(skylander => _repository.FindUpgrades(skylander) is not null).Select(catalog.GetUpgradeTree);
        var upgrades = trees.SelectMany(GetUpgrades).Distinct().ToLookup(upgrade => upgrade.Picture is not null);

        Assert.Equal("Star Struck!", Assert.Single(upgrades[false]).Name);
        AssertHaveTheirPictures("Upgrades", upgrades[true].Select(upgrade => upgrade.Picture!), UpgradesThatShareAPictureInTheGames);
    }

    private static IEnumerable<UpgradeInfo> GetUpgrades(UpgradeTree tree)
        => new[] { tree.SoulGem, tree.WowPow, tree.SkyChi }.OfType<UpgradeInfo>().Concat(tree.Base).Concat(tree.PathA.Upgrades).Concat(tree.PathB.Upgrades);

    private void AssertHaveTheirPictures(string folder, IEnumerable<string> expectedNames, params string[] sharedPictures)
    {
        var names = GetNames(folder);

        Assert.Equal(expectedNames.Order(StringComparer.Ordinal), names);
        AssertNoneIsStoredTwice([.. names.Except(sharedPictures)]);
    }

    private void AssertNoneIsStoredTwice(IReadOnlyList<string> names) => Assert.Distinct(names.Select(GetHash));

    private static IReadOnlyList<string> GetNames(string folder) =>
    [
        .. AssetLoader.GetAssets(new Uri(PicturesUri + folder), baseUri: null)
            .Select(uri => uri.AbsoluteUri[PicturesUri.Length..])
            .Where(name => name.LastIndexOf('/') == folder.Length)
            .Order(StringComparer.Ordinal),
    ];

    private string GetHash(string name)
    {
        using var picture = _pictures.OpenAsync(name).AsTask().GetAwaiter().GetResult();
        return Convert.ToHexString(SHA256.HashData(picture));
    }
}
