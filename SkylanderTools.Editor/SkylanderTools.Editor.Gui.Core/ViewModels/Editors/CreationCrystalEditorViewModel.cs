using System.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

using SkylanderTools.Editor.Gui.Core.Utilities;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a Creation Crystal (Imaginator): money, element, nickname, and the full
/// bit-packed appearance struct.</summary>
public sealed partial class CreationCrystalEditorViewModel : FigureEditorViewModel
{
    private const string BattleClassField = "Battle Class";
    private readonly int _battleClassIndex = IndexOf(BattleClassField);

    /// <summary>The strongly-typed figure under edit.</summary>
    public CreationCrystalFile Figure { get; }

    /// <summary>Editable rows for every packed appearance field except the battle class (which has its own dropdown).</summary>
    public IReadOnlyList<CyosFieldRowViewModel> AppearanceRows { get; }

    /// <summary>Selectable Imaginator battle classes.</summary>
    public IReadOnlyList<NamedCatalogEntry> BattleClasses { get; }

    /// <summary>The last-placed timestamp formatted for the read-only display.</summary>
    public string LastPlacedDisplay => StatFormat.Timestamp(Figure.LastPlaced);

    /// <summary>The last-reset timestamp formatted for the read-only display.</summary>
    public string LastResetDisplay => StatFormat.Timestamp(Figure.LastReset);

    /// <summary>Creates the Creation Crystal editor for <paramref name="figure"/>.</summary>
    public CreationCrystalEditorViewModel(CreationCrystalFile figure, ISkylanderRepository repository) : base(figure)
    {
        Figure = figure;
        BattleClasses = repository.GetBattleClasses();

        var rows = new List<CyosFieldRowViewModel>(CyosAppearance.Schema.Count);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
        {
            if (i == _battleClassIndex)
                continue; // surfaced as a dedicated dropdown instead of a numeric row

            var row = new CyosFieldRowViewModel(figure.Appearance, i);
            row.Changed += RaiseChanged;
            rows.Add(row);
        }
        AppearanceRows = rows;

        figure.PropertyChanged += OnFigurePropertyChanged;
    }

    /// <summary>The selected battle class (bound to the packed appearance field).</summary>
    public NamedCatalogEntry? SelectedBattleClass
    {
        get
        {
            var current = Figure.Appearance.Values[_battleClassIndex];
            foreach (var entry in BattleClasses)
            {
                if (entry.Id == current)
                    return entry;
            }
            return null;
        }
        set
        {
            if (value is null || Figure.Appearance.Values[_battleClassIndex] == value.Id)
                return;
            Figure.Appearance.Values[_battleClassIndex] = value.Id;
            OnPropertyChanged();
            RaiseChanged();
        }
    }

    private static int IndexOf(string fieldName)
    {
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
        {
            if (CyosAppearance.Schema[i].Name == fieldName)
                return i;
        }
        return 0;
    }

    /// <summary>The date component of the last-placed timestamp.</summary>
    public DateTimeOffset? LastPlacedDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure.LastPlaced);
        set => Figure.LastPlaced = DateTimeOffsetSplit.WithDate(Figure.LastPlaced, value);
    }

    /// <summary>The time component of the last-placed timestamp.</summary>
    public TimeSpan? LastPlacedTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure.LastPlaced);
        set => Figure.LastPlaced = DateTimeOffsetSplit.WithTime(Figure.LastPlaced, value);
    }

    /// <summary>The date component of the last-reset timestamp.</summary>
    public DateTimeOffset? LastResetDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure.LastReset);
        set => Figure.LastReset = DateTimeOffsetSplit.WithDate(Figure.LastReset, value);
    }

    /// <summary>The time component of the last-reset timestamp.</summary>
    public TimeSpan? LastResetTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure.LastReset);
        set => Figure.LastReset = DateTimeOffsetSplit.WithTime(Figure.LastReset, value);
    }

    private void OnFigurePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(CreationCrystalFile.LastPlaced):
                OnPropertyChanged(nameof(LastPlacedDate));
                OnPropertyChanged(nameof(LastPlacedTime));
                OnPropertyChanged(nameof(LastPlacedDisplay));
                break;
            case nameof(CreationCrystalFile.LastReset):
                OnPropertyChanged(nameof(LastResetDate));
                OnPropertyChanged(nameof(LastResetTime));
                OnPropertyChanged(nameof(LastResetDisplay));
                break;
        }

        RaiseChanged();
    }
}
