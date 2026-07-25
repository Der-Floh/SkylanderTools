using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.Display;

/// <summary>An editable quest row - either a boolean (complete/incomplete) or a numeric progress value -
/// that writes edits straight back to the underlying figure fields.</summary>
public sealed partial class QuestDisplayRow : ObservableObject
{
    /// <summary>Resource key for the quest icon.</summary>
    public string IconKey { get; }

    /// <summary>The quest's display label.</summary>
    public string Label { get; }

    /// <summary>Null for boolean (Complete/Incomplete) quests; the display ceiling for numeric ones.</summary>
    public decimal? Maximum { get; }

    private readonly Action<ushort>? _writeNumeric;
    private readonly Action<bool>? _writeBoolean;

    /// <summary>The numeric progress value (for numeric quests).</summary>
    [ObservableProperty]
    public partial ushort NumericValue { get; set; }

    /// <summary>The completion flag (for boolean quests).</summary>
    [ObservableProperty]
    public partial bool BooleanValue { get; set; }

    /// <summary>Whether this quest is boolean rather than numeric.</summary>
    public bool IsBoolean => Maximum is null;

    /// <summary>The formatted value shown next to the label ("Complete"/"Incomplete" or "value / max").</summary>
    public string ValueDisplay => IsBoolean
        ? (BooleanValue ? "Complete" : "Incomplete")
        : $"{NumericValue} / {Maximum}";

    private QuestDisplayRow(string iconKey, string label, decimal? maximum, ushort numericValue, bool booleanValue,
        Action<ushort>? writeNumeric, Action<bool>? writeBoolean)
    {
        IconKey = iconKey;
        Label = label;
        Maximum = maximum;
        NumericValue = numericValue;
        BooleanValue = booleanValue;
        _writeNumeric = writeNumeric;
        _writeBoolean = writeBoolean;
    }

    /// <summary>Creates a numeric quest row bound to a byte/ushort figure field.</summary>
    public static QuestDisplayRow ForNumeric(string iconKey, string label, ushort value, decimal maximum, Action<ushort> write)
        => new(iconKey, label, maximum, value, false, write, null);

    /// <summary>Creates a boolean (complete/incomplete) quest row bound to a figure flag.</summary>
    public static QuestDisplayRow ForBoolean(string iconKey, string label, bool value, Action<bool> write)
        => new(iconKey, label, null, 0, value, null, write);

    partial void OnNumericValueChanged(ushort value)
    {
        _writeNumeric?.Invoke(value);
        OnPropertyChanged(nameof(ValueDisplay));
    }

    partial void OnBooleanValueChanged(bool value)
    {
        _writeBoolean?.Invoke(value);
        OnPropertyChanged(nameof(ValueDisplay));
    }
}

/// <summary>Builds the editable quest rows for a figure, per its originating game (Giants / SWAP Force).</summary>
public static class QuestDisplayResolver
{
    // Icon keys resolve to paths via Icons.axaml (see ResourceKeyConverter).
    private const string MonsterMasherIconKey = "MonsterMasherIcon";
    private const string ChowHoundIconKey = "ChowHoundIcon";
    private const string ArenaArtistIconKey = "ArenaArtistIcon";
    private const string BattleChampIconKey = "BattleChampIcon";
    private const string HeroicChallengerIconKey = "HeroicChallengerIcon";
    private const string ElementalistIconKey = "ElementalistIcon";

    private static readonly NumericQuestField MonsterMasher = new(MonsterMasherIconKey, f => f.MonsterMasherProgress, (f, v) => f.MonsterMasherProgress = v);
    private static readonly NumericQuestField BadguyBasher = new(MonsterMasherIconKey, f => f.BadguyBasherProgress, (f, v) => f.BadguyBasherProgress = v);
    private static readonly NumericQuestField ChowHound = new(ChowHoundIconKey, f => f.ChowHoundProgress, (f, v) => f.ChowHoundProgress = (byte)v);
    private static readonly BooleanQuestField ArenaArtist = new(ArenaArtistIconKey, f => f.ArenaArtistComplete, (f, v) => f.ArenaArtistComplete = v);
    private static readonly NumericQuestField BattleChamp = new(BattleChampIconKey, f => f.BattleChampProgress, (f, v) => f.BattleChampProgress = (byte)v);
    private static readonly BooleanQuestField HeroicChallenger = new(HeroicChallengerIconKey, f => f.HeroicChallengerComplete, (f, v) => f.HeroicChallengerComplete = v);
    private static readonly NumericQuestField Elementalist = new(ElementalistIconKey, f => f.ElementalistProgress, (f, v) => f.ElementalistProgress = v);

    // Both games share the same six physical quest slots and backing bytes; only the label and max differ
    // per game (and slot 1's field: Monster Masher on Giants, Bad Guy Basher on SWAP Force).
    private static readonly IReadOnlyDictionary<SkylanderGame, IReadOnlyList<QuestBinding>> QuestsByGame =
        new Dictionary<SkylanderGame, IReadOnlyList<QuestBinding>>
        {
            [SkylanderGame.Giants] =
            [
                new(MonsterMasher, "Monster Masher", 1000),
                new(ChowHound, "Chow Hound", 50),
                new(ArenaArtist, "Arena Artist"),
                new(BattleChamp, "Battle Champ", 10),
                new(HeroicChallenger, "Heroic Challenger"),
                new(Elementalist, "Elementalist", 7500),
            ],
            [SkylanderGame.SwapForce] =
            [
                new(BadguyBasher, "Bad Guy Basher", 1000),
                new(ChowHound, "Fruit Frontiersman", 15),
                new(ArenaArtist, "Flawless Challenger"),
                new(BattleChamp, "True Gladiator", 10),
                new(HeroicChallenger, "Totally Maxed Out"),
                new(Elementalist, "Elementalist", 7500),
            ],
        };

    /// <summary>Returns the quest rows for the figure's game, or an empty list for games without quests.</summary>
    public static IReadOnlyList<QuestDisplayRow> Resolve(SkyObjectEntry? entry, SkylanderFile file)
        => entry?.Game is { } game && QuestsByGame.TryGetValue(game, out var bindings)
            ? [.. bindings.Select(b => b.Field.ToRow(b.Label, b.Maximum, file))]
            : [];

    private abstract record QuestField(string IconKey)
    {
        public abstract QuestDisplayRow ToRow(string label, decimal maximum, SkylanderFile file);
    }

    private sealed record NumericQuestField(string IconKey, Func<SkylanderFile, ushort> Get, Action<SkylanderFile, ushort> Set)
        : QuestField(IconKey)
    {
        public override QuestDisplayRow ToRow(string label, decimal maximum, SkylanderFile file)
            => QuestDisplayRow.ForNumeric(IconKey, label, Get(file), maximum, v => Set(file, v));
    }

    private sealed record BooleanQuestField(string IconKey, Func<SkylanderFile, bool> Get, Action<SkylanderFile, bool> Set)
        : QuestField(IconKey)
    {
        public override QuestDisplayRow ToRow(string label, decimal maximum, SkylanderFile file)
            => QuestDisplayRow.ForBoolean(IconKey, label, Get(file), v => Set(file, v));
    }

    private sealed record QuestBinding(QuestField Field, string Label, decimal Maximum = 0);
}
