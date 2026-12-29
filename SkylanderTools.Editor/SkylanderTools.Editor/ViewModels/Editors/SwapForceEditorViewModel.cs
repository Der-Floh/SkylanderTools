using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The editor of a SWAP Force figure, of which one half can be missing. Each half has a nickname, upgrades and a play history of
/// its own. Everything else is stored in the top half.</summary>
public sealed partial class SwapForceEditorViewModel : FigureEditorViewModel, IDisposable
{
    /// <param name="halves">The halves that are there, starting with the top.</param>
    public SwapForceEditorViewModel(IReadOnlyList<SwapForceHalfViewModel> halves) : base(halves[0].Editor.AdvancedMode)
    {
        Halves = halves;
        Main = halves.FirstOrDefault(half => half.Info.Half is SwapForceHalf.Top)?.Editor;

        foreach (var half in halves)
            half.Editor.Upgrades.PropertyChanged += OnUpgradesChanged;
        if (Main is not null)
        {
            Main.PropertyChanged += OnMainChanged;
            Main.PageRequested += ShowPage;
        }
    }

    /// <summary>The halves that are there, starting with the top.</summary>
    public IReadOnlyList<SwapForceHalfViewModel> Halves { get; }

    /// <summary>The editor of the top half, or <see langword="null"/> if it is missing.</summary>
    public SkylanderEditorViewModel? Main { get; }

    /// <summary>Whether both halves are there.</summary>
    public bool IsWhole => Halves.Count > 1;

    /// <summary>What to tell about the half that is missing, if one is.</summary>
    [ObservableProperty]
    public partial MissingHalfViewModel? MissingHalf { get; set; }

    /// <summary>How many of the upgrades of both halves are bought, as text.</summary>
    public string UpgradeSummary => UpgradeTreeViewModel.Summarize(Halves.Select(half => half.Editor.Upgrades));

    /// <inheritdoc/>
    public override LevelProgress? Level => Main?.Level;

    /// <inheritdoc/>
    public override ObservableObject? GetPage(EditorPage page) => page == EditorPage.Figure ? this : Main?.GetPage(page);

    /// <inheritdoc/>
    public override void RefreshPictures()
    {
        foreach (var half in Halves)
            half.Editor.RefreshPictures();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var half in Halves)
            half.Editor.Upgrades.PropertyChanged -= OnUpgradesChanged;
        if (Main is null)
            return;

        Main.PropertyChanged -= OnMainChanged;
        Main.PageRequested -= ShowPage;
    }

    private void OnUpgradesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UpgradeTreeViewModel.Summary))
            OnPropertyChanged(nameof(UpgradeSummary));
    }

    private void OnMainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Level))
            OnPropertyChanged(nameof(Level));
    }
}
