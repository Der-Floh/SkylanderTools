using Avalonia;
using Avalonia.Headless.XUnit;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class QuestIconTests
{
    private const string OwnQuestIcon = "FigureIcon";

    public static TheoryData<ushort, string> SkylanderOfEveryElement => new(TestFigures.Repository.Games
        .Single(game => game.Game == SkylanderGame.SpyrosAdventure).Skylanders.DistinctBy(skylander => skylander.Element)
        .Select(skylander => ((ushort)skylander.Id!, skylander.Element.ToString()!)));

    [AvaloniaTheory]
    [MemberData(nameof(SkylanderOfEveryElement))]
    public void EveryQuestThatSkylandersShare_HasAnIconOfItsOwn(ushort characterId, string element)
    {
        var groups = QuestGroupViewModel.CreateFor(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog);

        Assert.All(groups, group =>
        {
            var icons = group.Quests.Select(quest => quest.IconKey).ToList();
            Assert.Equal(9, icons.Count);
            Assert.Distinct(icons);
            Assert.Equal(OwnQuestIcon, icons[^1]);
            Assert.All(icons, icon => Assert.True(Application.Current!.TryGetResource(icon, null, out _), $"{element} has no icon {icon}."));
        });
    }
}
