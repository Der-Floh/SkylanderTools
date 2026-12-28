using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.ViewModels;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class VehicleModsViewModelTests
{
    private readonly VehicleFile _figure = TestFigures.Create<VehicleFile>(TestFigures.JetStream);
    private readonly VehicleEditorViewModel _editor;

    public VehicleModsViewModelTests() => _editor = CreateEditor(_figure);

    private VehicleModsViewModel Mods => _editor.Mods!;

    [Fact]
    public void ANewVehicle_HasItsStarterMods()
    {
        Assert.Equal(["Performance", "Specialty", "Horn"], Mods.Groups.Select(group => group.Title));
        Assert.Equal("Wind Slashers, Wind Frenzies, Turbine Trumpet Horn", Mods.Summary);
        Assert.Equal(["Starter", null, null, "SuperCharged"], Mods.Groups[0].Mods.Select(mod => mod.Option.Note));
        Assert.Equal(["Starter", null, null, "SuperCharged"], Mods.Groups[1].Mods.Select(mod => mod.Option.Note));
        Assert.All(Mods.Groups[2].Mods, horn => Assert.Null(horn.Option.Note));
        Assert.Same(Mods, _editor.GetPage(EditorPage.Mods));
    }

    [Theory]
    [InlineData(0, 3, "Brassfeather Wings, Wind Frenzies, Turbine Trumpet Horn", 0x003)]
    [InlineData(1, 1, "Wind Slashers, Vortex Core Turbine, Turbine Trumpet Horn", 0x010)]
    [InlineData(2, 2, "Wind Slashers, Wind Frenzies, Air Horn", 0x200)]
    public void ChoosingAMod_OnlyChangesItsKind(int group, int mod, string expectedSummary, ushort expectedFlags)
    {
        Mods.Groups[group].Mods[mod].IsSelected = true;

        Assert.Equal(expectedFlags, _figure.ModFlags);
        Assert.Equal(expectedSummary, Mods.Summary);
        Assert.Same(Mods.Groups[group].Mods[mod], Assert.Single(Mods.Groups[group].Mods, tile => tile.IsSelected));
    }

    [Fact]
    public void ChangingTheRawFlags_MovesTheSelection()
    {
        var changes = new List<string?>();
        Mods.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        _figure.ModFlags = 0x0321;

        Assert.Equal([1, 2, 3], Mods.Groups.Select(group => group.Mods.Index().Single(mod => mod.Item.IsSelected).Index));
        Assert.Equal([nameof(VehicleModsViewModel.Summary)], changes);
    }

    [Fact]
    public void AnUnknownMod_IsKeptWithoutASelection()
    {
        _figure.ModFlags = 0x0007;

        Assert.DoesNotContain(Mods.Groups[0].Mods, mod => mod.IsSelected);
        Assert.Equal("Unknown (#7), Wind Frenzies, Turbine Trumpet Horn", Mods.Summary);

        Mods.Groups[2].Mods[1].IsSelected = true;
        Assert.Equal(0x0107, _figure.ModFlags);
    }

    [Fact]
    public void AVehicleWithoutMods_HasNoPageForThem()
    {
        var editor = CreateEditor(TestFigures.Create<VehicleFile>(TestFigures.DoomJet));

        Assert.Null(editor.Mods);
        Assert.Null(editor.GetPage(EditorPage.Mods));
    }

    private static VehicleEditorViewModel CreateEditor(VehicleFile figure) => new(figure, TestFigures.Catalog, new AdvancedModeViewModel());
}
