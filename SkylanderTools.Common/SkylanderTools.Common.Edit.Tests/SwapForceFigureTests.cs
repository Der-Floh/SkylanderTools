using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SwapForceFigureTests
{
    private const int HootLoop = 8;
    private const int FreeRanger = 1;
    private const int BlastZone = 4;
    private const int WashBuckler = 15;

    private static readonly IReadOnlyList<SkylanderEntry> Halves =
        [.. SkyFileTestHelper.CreateRepository().Games.SelectMany(game => game.Skylanders).Where(entry => entry is { Half: not null, Existence: not SkyExistence.Placeholder })];

    // The names that SWAP Force itself gives the halves.
    [Theory]
    [InlineData(0, "Boom", "Jet", SwapSkill.Rocket)]
    [InlineData(FreeRanger, "Free", "Ranger", SwapSkill.Spin)]
    [InlineData(2, "Rubble", "Rouser", SwapSkill.Dig)]
    [InlineData(3, "Doom", "Stone", SwapSkill.Spin)]
    [InlineData(BlastZone, "Blast", "Zone", SwapSkill.Rocket)]
    [InlineData(5, "Fire", "Kraken", SwapSkill.Bounce)]
    [InlineData(6, "Stink", "Bomb", SwapSkill.Sneak)]
    [InlineData(7, "Grilla", "Drilla", SwapSkill.Dig)]
    [InlineData(HootLoop, "Hoot", "Loop", SwapSkill.Teleport)]
    [InlineData(9, "Trap", "Shadow", SwapSkill.Sneak)]
    [InlineData(10, "Magna", "Charge", SwapSkill.Speed)]
    [InlineData(11, "Spy", "Rise", SwapSkill.Climb)]
    [InlineData(12, "Night", "Shift", SwapSkill.Teleport)]
    [InlineData(13, "Rattle", "Shake", SwapSkill.Bounce)]
    [InlineData(14, "Freeze", "Blade", SwapSkill.Speed)]
    [InlineData(WashBuckler, "Wash", "Buckler", SwapSkill.Climb)]
    public void EveryHalf_GivesItsPartOfTheName(int character, string top, string bottom, SwapSkill skill)
    {
        Assert.Equal($"{top} {bottom}", new SwapForceFigure(FindTop(character), FindBottom(character)).Name);
        Assert.Equal($"{top} Jet", new SwapForceFigure(FindTop(character), FindBottom(0)).Name);
        Assert.Equal($"Boom {bottom}", new SwapForceFigure(FindTop(0), FindBottom(character)).Name);
        Assert.Equal(skill, FindBottom(character).SwapSkill);
        Assert.Null(FindTop(character).SwapSkill);
    }

    [Fact]
    public void SpecialVersions_AreNamedAfterTheirTop()
    {
        const string dark = "0x2402";

        Assert.Equal("Dark Blast Zone", new SwapForceFigure(FindTop(BlastZone, dark), FindBottom(BlastZone, dark)).Name);
        Assert.Equal("Dark Blast Buckler", new SwapForceFigure(FindTop(BlastZone, dark), FindBottom(WashBuckler)).Name);
        Assert.Equal("Wash Zone", new SwapForceFigure(FindTop(WashBuckler), FindBottom(BlastZone, dark)).Name);
    }

    [Fact]
    public void SingleHalf_KeepsItsName()
    {
        Assert.Equal("Hoot Loop (Top)", new SwapForceFigure(FindTop(HootLoop), null).Name);
        Assert.Equal("Hoot Loop (Bottom)", new SwapForceFigure(null, FindBottom(HootLoop)).Name);
    }

    [Fact]
    public void Elements_AreThoseOfBothHalves()
    {
        Assert.Equal([SkylanderElement.Magic, SkylanderElement.Air], new SwapForceFigure(FindTop(HootLoop), FindBottom(FreeRanger)).Elements);
        Assert.Equal([SkylanderElement.Magic], new SwapForceFigure(FindTop(HootLoop), FindBottom(HootLoop)).Elements);
        Assert.Equal([SkylanderElement.Air], new SwapForceFigure(null, FindBottom(FreeRanger)).Elements);
    }

    [Fact]
    public void EveryTop_HasABottomOfTheSameVersion()
    {
        Assert.Equal(60, Halves.Count);
        Assert.All(Halves.GroupBy(half => (half.WholeName, half.VariantId)), figure =>
            Assert.Equal([SwapForceHalf.Bottom, SwapForceHalf.Top], figure.Select(half => half.Half!.Value).OrderDescending()));
        Assert.All(Halves.Where(half => half.Half is SwapForceHalf.Bottom), half => Assert.NotNull(half.SwapSkill));
    }

    private static SkylanderEntry FindTop(int character, string variant = "0x2000") => Halves.Single(half => half.Id == 2000 + character && half.VariantId == variant);

    private static SkylanderEntry FindBottom(int character, string variant = "0x2000") => Halves.Single(half => half.Id == 1000 + character && half.VariantId == variant);
}
