using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureStoreServ;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class FigureFileNameTests
{
    [Theory]
    [InlineData(19, 0x0000, "Trigger Happy.sky", null)]
    [InlineData(19, 0x0000, "trigger happy.SKY", null)]
    [InlineData(19, 0x0000, "Trigger Happy (L).sky", "(L)")]
    [InlineData(19, 0x0000, "/games/Trigger Happy - R.sky", "(R)")]
    [InlineData(19, 0x0000, "Trigger Happy (2).sky", "(2)")]
    [InlineData(19, 0x0000, "dump_0013.sky", "(dump_0013)")]
    [InlineData(419, 0x0000, "Trigger Happy (Legendary).sky", null)]
    [InlineData(419, 0x0000, "Legendary Trigger Happy.sky", null)]
    [InlineData(419, 0x0000, "Legendary Trigger Happy (Anna).sky", "(Anna)")]
    [InlineData(419, 0x0000, "Trigger Happy (Anna).sky", "(Anna)")]
    [InlineData(419, 0x0000, "Trigger Happy Legendary.sky", null)]
    [InlineData(2008, 0x2000, "Hoot Loop (Top) (3).sky", "(3)")]
    [InlineData(2008, 0x2000, "Hoot Loop Top.sky", null)]
    [InlineData(1008, 0x2000, "Hoot Loop Bottom (3).sky", "(3)")]
    public void Suffix_IsWhatTheNameTellsBeyondTheFigure(ushort characterId, ushort variant, string file, string? expected)
        => Assert.Equal(expected, FigureFileName.GetSuffix(TestCatalog.Find(characterId, variant), file));

    [Theory]
    [InlineData(null, 1, "Trigger Happy (Legendary).sky")]
    [InlineData(null, 2, "Trigger Happy (Legendary) (2).sky")]
    [InlineData("(L)", 1, "Trigger Happy (Legendary) (L).sky")]
    [InlineData("(L)", 3, "Trigger Happy (Legendary) (L) (3).sky")]
    [InlineData("(../L)", 1, "Trigger Happy (Legendary) (.._L).sky")]
    public void Path_LeadsToWhereTheAppKeepsTheFigure(string? suffix, int number, string expected)
    {
        var entry = TestCatalog.Find(419);

        Assert.Equal(Path.Combine(Path.GetDirectoryName(entry.SkyFilePath)!, expected), FigureFileName.GetPath(entry, suffix, number));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("(12)", true)]
    [InlineData("(L)", false)]
    [InlineData("(2) (3)", false)]
    public void Number_TellsNothingToTheUser(string? suffix, bool expected) => Assert.Equal(expected, FigureFileName.IsNumber(suffix));

    [Fact]
    public void EveryFigure_HasAPlaceOfItsOwn()
    {
        var paths = TestCatalog.Repository.Games.SelectMany(game => game.Entries)
            .Where(entry => entry is { Id: not null, VariantNumber: not null, Existence: SkyExistence.Normal })
            .Select(entry => FigureFileName.GetPath(entry))
            .ToList();

        Assert.Equal(paths.Distinct(StringComparer.OrdinalIgnoreCase), paths);
        Assert.All(paths, path => Assert.Null(FigureFileName.GetSuffix(TestCatalog.Repository.Games.SelectMany(game => game.Entries).First(entry => entry.SkyFilePath == path), path)));
    }
}
