using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a SuperChargers vehicle: progress, upgrades, mods, looks and play history.</summary>
public sealed class VehicleEditorViewModel : FigureEditorViewModel
{
    /// <param name="figure">The figure under edit.</param>
    /// <param name="catalog">Provides the names, pictures and choices.</param>
    /// <param name="advancedMode">Whether the values the game counts by itself can be edited.</param>
    public VehicleEditorViewModel(VehicleFile figure, IFigureCatalogService catalog, AdvancedModeViewModel advancedMode) : base(figure, advancedMode)
    {
        Figure = figure;

        var options = catalog.GetVehicleOptions();
        Decoration = new(options.Decorations, () => figure.Decoration, id => figure.Decoration = (byte)id);
        Topper = new(options.Toppers, () => figure.Topper, id => figure.Topper = (byte)id);
        Neon = new(options.Neons, () => figure.Neon, id => figure.Neon = (byte)id);
        Shout = new(options.Shouts, () => figure.Shout, id => figure.Shout = (byte)id);
        if (catalog.GetVehicleMods(figure.Entry) is { } mods)
            Mods = new(figure, mods);

        History = new(
            new("Last reset", () => figure.LastReset, value => figure.LastReset = value),
            new("Last placed", () => figure.LastPlaced, value => figure.LastPlaced = value),
            () => figure.CumulativeSeconds,
            value => figure.CumulativeSeconds = value,
            advancedMode);
        figure.PropertyChanged += OnFigureChanged;
    }

    /// <summary>The figure under edit.</summary>
    public VehicleFile Figure { get; }

    public OptionSelectorViewModel Decoration { get; }

    public OptionSelectorViewModel Topper { get; }

    public OptionSelectorViewModel Neon { get; }

    public OptionSelectorViewModel Shout { get; }

    /// <summary>The mods, or <see langword="null"/> if none fit on the vehicle.</summary>
    public VehicleModsViewModel? Mods { get; }

    public PlayHistoryViewModel History { get; }

    /// <summary>The bought upgrades.</summary>
    public IReadOnlyList<UpgradeLevelViewModel> Upgrades =>
        [new("Shield", "ShieldIcon", Figure.ShieldLevel), new("Weapon", "WeaponIcon", Figure.WeaponLevel)];

    /// <summary>The experience at which every level starts.</summary>
    public IReadOnlyList<double> LevelStarts { get; } = LevelProgress.GetLevelStarts(VehicleFile.MaxLevel, SkylanderLevels.EarlyFigureGiantsExperienceCap);

    /// <inheritdoc/>
    public override LevelProgress Level
        => LevelProgress.Create(Figure.Level, VehicleFile.MaxLevel, Figure.Experience, SkylanderLevels.EarlyFigureGiantsExperienceCap);

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page == EditorPage.Mods ? Mods : base.GetPage(page);

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VehicleFile.Experience))
            OnPropertyChanged(nameof(Level));
        else if (e.PropertyName == nameof(VehicleFile.VehicleFlags))
            OnPropertyChanged(nameof(Upgrades));
        else if (e.PropertyName == nameof(VehicleFile.ModFlags))
            Mods?.Refresh();
    }
}
