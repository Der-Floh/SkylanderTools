using System.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a Skylander: hat, upgrades, Heroic Challenges, quests, stats and timestamps.</summary>
public sealed class SkylanderEditorViewModel : FigureEditorViewModel
{
    /// <summary>The figure under edit.</summary>
    public SkylanderFile Figure { get; }

    /// <summary>The hat the figure wears.</summary>
    public OptionSelectorViewModel Hat { get; }

    /// <summary>The figure's upgrades.</summary>
    public UpgradeTreeViewModel Upgrades { get; }

    /// <summary>The Heroic Challenges of Spyro's Adventure and Giants.</summary>
    public IReadOnlyList<HeroicChallengeViewModel> HeroicChallenges { get; }

    /// <summary>The quests of every game that has some for this figure.</summary>
    public IReadOnlyList<QuestGroupViewModel> QuestGroups { get; }

    /// <summary>Whether there are any quests for this figure.</summary>
    public bool HasQuests => QuestGroups.Count != 0;

    /// <summary>When the figure was first played.</summary>
    public TimestampViewModel FirstPlayed { get; }

    /// <summary>When the figure was last played.</summary>
    public TimestampViewModel LastPlayed { get; }

    /// <summary>Creates the panel for <paramref name="figure"/>.</summary>
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    public SkylanderEditorViewModel(SkylanderFile figure, IFigureCatalogService catalog) : base(figure, catalog.GetInfo(figure))
    {
        Figure = figure;
        Hat = new(catalog.GetHats(), () => figure.HatEquipId, id => figure.HatEquipId = (ushort)id);
        Upgrades = new(figure, catalog.GetUpgradeTreeShape(figure.Entry));
        HeroicChallenges = [.. catalog.GetHeroicChallenges().Select(challenge => new HeroicChallengeViewModel(figure, challenge))];
        QuestGroups = QuestGroupViewModel.CreateFor(figure);
        FirstPlayed = new(() => figure.FirstPlayed, value => figure.FirstPlayed = value);
        LastPlayed = new(() => figure.LastPlayed, value => figure.LastPlayed = value);
        figure.PropertyChanged += OnFigureChanged;
    }

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The stats show the progress of this quest as well.
        if (e.PropertyName != nameof(SkylanderFile.MonsterMasherProgress))
            return;

        foreach (var quest in QuestGroups.SelectMany(group => group.Quests))
            quest.Refresh();
    }
}
