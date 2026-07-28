using System.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

using SkylanderTools.Editor.Gui.Core.Utilities;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a Creation Crystal (Imaginator): money, element, nickname, and the full
/// bit-packed appearance struct.</summary>
public sealed partial class CreationCrystalEditorViewModel : FigureEditorViewModel
{
    /// <summary>The strongly-typed figure under edit.</summary>
    public CreationCrystalFile Figure { get; }

    /// <summary>Editable rows for every packed appearance field.</summary>
    public IReadOnlyList<CyosFieldRowViewModel> AppearanceRows { get; }

    /// <summary>The last-placed timestamp formatted for the read-only display.</summary>
    public string LastPlacedDisplay => StatFormat.Timestamp(Figure.LastPlaced);

    /// <summary>The last-reset timestamp formatted for the read-only display.</summary>
    public string LastResetDisplay => StatFormat.Timestamp(Figure.LastReset);

    /// <summary>Creates the Creation Crystal editor for <paramref name="figure"/>.</summary>
    public CreationCrystalEditorViewModel(CreationCrystalFile figure) : base(figure)
    {
        Figure = figure;

        var rows = new List<CyosFieldRowViewModel>(CyosAppearance.Schema.Count);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
        {
            var row = new CyosFieldRowViewModel(figure.Appearance, i);
            row.Changed += RaiseChanged;
            rows.Add(row);
        }
        AppearanceRows = rows;

        figure.PropertyChanged += OnFigurePropertyChanged;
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
