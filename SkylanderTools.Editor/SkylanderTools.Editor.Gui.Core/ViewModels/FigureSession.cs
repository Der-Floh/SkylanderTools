using Avalonia.Platform.Storage;

using KellermanSoftware.CompareNetObjects;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>Owns the identity of a figure-editing session - the source path/handle it was loaded from and
/// the saved-state baseline used to detect unsaved changes. Keeps that persistence bookkeeping out of
/// <see cref="MainViewModel"/>, which owns the live figure and its notifications.</summary>
internal sealed class FigureSession
{
    private static readonly CompareLogic ChangeComparer = new(new ComparisonConfig
    {
        ComparePrivateProperties = false,
        ComparePrivateFields = false,
        MembersToIgnore = [nameof(SkylanderFile.Entry), nameof(SkylanderFile.Group)],
    });

    /// <summary>The local filesystem path the figure was loaded from, or null (browser / from portal).</summary>
    public string? FilePath { get; set; }

    /// <summary>The storage handle the figure was loaded from, kept alive so a later save can write straight
    /// back to it instead of prompting a new picker.</summary>
    public IStorageFile? StorageFile { get; private set; }

    /// <summary>The last-saved snapshot the live figure is diffed against, or null when nothing is loaded.</summary>
    public SkylanderFile? Baseline { get; private set; }

    /// <summary>Replaces the tracked storage handle, disposing the previous one unless it's the same handle.</summary>
    public void SetStorageFile(IStorageFile? file)
    {
        if (!ReferenceEquals(StorageFile, file))
            StorageFile?.Dispose();
        StorageFile = file;
    }

    /// <summary>Snapshots <paramref name="figure"/> as the new saved-state baseline.</summary>
    public void CaptureBaseline(SkylanderFile figure) => Baseline = (SkylanderFile)figure.Clone();

    /// <summary>Forgets the current session - path, handle, and baseline.</summary>
    public void Clear()
    {
        FilePath = null;
        SetStorageFile(null);
        Baseline = null;
    }

    /// <summary>Whether <paramref name="figure"/> differs from the saved-state baseline.</summary>
    public bool HasChanges(SkylanderFile? figure)
        => Baseline is not null && figure is not null && !ChangeComparer.Compare(Baseline, figure).AreEqual;
}
