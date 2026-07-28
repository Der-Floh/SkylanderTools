using System.Collections.ObjectModel;
using System.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

using SkylanderTools.Editor.Gui.Core.Utilities;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Editor panel for a SuperChargers vehicle: experience, gearbits, upgrade flags, mods, and
/// cosmetic ids.</summary>
public sealed partial class VehicleEditorViewModel : FigureEditorViewModel
{
    /// <summary>The strongly-typed figure under edit.</summary>
    public VehicleFile Figure { get; }

    /// <summary>Selectable decoration cosmetics.</summary>
    public IReadOnlyList<NamedCatalogEntry> Decorations { get; }

    /// <summary>Selectable topper cosmetics.</summary>
    public IReadOnlyList<NamedCatalogEntry> Toppers { get; }

    /// <summary>Selectable neon cosmetics.</summary>
    public IReadOnlyList<NamedCatalogEntry> Neons { get; }

    /// <summary>Selectable shout cosmetics.</summary>
    public IReadOnlyList<NamedCatalogEntry> Shouts { get; }

    /// <summary>The last-placed timestamp formatted for the read-only display.</summary>
    public string LastPlacedDisplay => StatFormat.Timestamp(Figure.LastPlaced);

    /// <summary>The last-reset timestamp formatted for the read-only display.</summary>
    public string LastResetDisplay => StatFormat.Timestamp(Figure.LastReset);

    /// <summary>Creates the vehicle editor for <paramref name="figure"/>.</summary>
    public VehicleEditorViewModel(VehicleFile figure, ISkylanderRepository repository) : base(figure)
    {
        Figure = figure;

        var cosmetics = repository.GetVehicleCosmetics();
        Decorations = cosmetics?.Decoration ?? [];
        Toppers = cosmetics?.Topper ?? [];
        Neons = cosmetics?.Neon ?? [];
        Shouts = cosmetics?.Shout ?? [];

        figure.PropertyChanged += OnFigurePropertyChanged;
    }

    /// <summary>The selected decoration entry (bound to <see cref="VehicleFile.Decoration"/>).</summary>
    public NamedCatalogEntry? SelectedDecoration
    {
        get => Find(Decorations, Figure.Decoration);
        set { if (value is not null) Figure.Decoration = (byte)value.Id; }
    }

    /// <summary>The selected topper entry (bound to <see cref="VehicleFile.Topper"/>).</summary>
    public NamedCatalogEntry? SelectedTopper
    {
        get => Find(Toppers, Figure.Topper);
        set { if (value is not null) Figure.Topper = (byte)value.Id; }
    }

    /// <summary>The selected neon entry (bound to <see cref="VehicleFile.Neon"/>).</summary>
    public NamedCatalogEntry? SelectedNeon
    {
        get => Find(Neons, Figure.Neon);
        set { if (value is not null) Figure.Neon = (byte)value.Id; }
    }

    /// <summary>The selected shout entry (bound to <see cref="VehicleFile.Shout"/>).</summary>
    public NamedCatalogEntry? SelectedShout
    {
        get => Find(Shouts, Figure.Shout);
        set { if (value is not null) Figure.Shout = (byte)value.Id; }
    }

    private static NamedCatalogEntry? Find(IReadOnlyList<NamedCatalogEntry> entries, byte id)
    {
        foreach (var entry in entries)
        {
            if (entry.Id == id)
                return entry;
        }
        return null;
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
            case nameof(VehicleFile.LastPlaced):
                OnPropertyChanged(nameof(LastPlacedDate));
                OnPropertyChanged(nameof(LastPlacedTime));
                OnPropertyChanged(nameof(LastPlacedDisplay));
                break;
            case nameof(VehicleFile.LastReset):
                OnPropertyChanged(nameof(LastResetDate));
                OnPropertyChanged(nameof(LastResetTime));
                OnPropertyChanged(nameof(LastResetDisplay));
                break;
            case nameof(VehicleFile.Decoration):
                OnPropertyChanged(nameof(SelectedDecoration));
                break;
            case nameof(VehicleFile.Topper):
                OnPropertyChanged(nameof(SelectedTopper));
                break;
            case nameof(VehicleFile.Neon):
                OnPropertyChanged(nameof(SelectedNeon));
                break;
            case nameof(VehicleFile.Shout):
                OnPropertyChanged(nameof(SelectedShout));
                break;
        }

        RaiseChanged();
    }
}
