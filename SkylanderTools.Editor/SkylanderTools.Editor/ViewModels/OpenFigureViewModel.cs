using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>A figure that is open. There can be several of them while Portal Mode is on, each with changes of its own. The halves of a SWAP
/// Force figure can come and go one by one.</summary>
public sealed partial class OpenFigureViewModel : ObservableObject, IDisposable
{
    private readonly IFigureCatalogService _catalog;
    private readonly List<FigureSession> _sessions;
    private IReadOnlyList<SkyFileEditorViewModel?> _halfEditors = [];

    /// <param name="session">The content of the figure, or of the first half of a SWAP Force figure.</param>
    /// <param name="catalog">Describes SWAP Force figures.</param>
    public OpenFigureViewModel(FigureSession session, IFigureCatalogService catalog)
    {
        _catalog = catalog;
        _sessions = [session];
        Info = session.Info;
        session.Changed += Update;
        Update();
    }

    /// <summary>The content of every chip of the figure: one, or the halves of a SWAP Force figure that are there, starting with the top.</summary>
    public IReadOnlyList<FigureSession> Sessions => _sessions;

    /// <summary>The identity of the figure.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial FigureInfo Info { get; private set; }

    /// <summary>The editor of the figure, or <see langword="null"/> if it has nothing to edit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial FigureEditorViewModel? Editor { get; private set; }

    /// <summary>Whether the figure differs from its last saved state.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details))]
    public partial bool HasChanges { get; private set; }

    /// <summary>The level or the kind of the figure, and whether it has changes.</summary>
    public string Details
    {
        get
        {
            var details = Editor?.Level?.LevelText ?? Info.TypeName;
            return HasChanges ? $"{details} · not saved" : details;
        }
    }

    /// <summary>The half that is missing, or <see langword="null"/> if the figure is complete.</summary>
    public SwapForceHalf? MissingHalf => _sessions switch
    {
        [{ Half.Half: SwapForceHalf.Top }] => SwapForceHalf.Bottom,
        [{ Half.Half: SwapForceHalf.Bottom }] => SwapForceHalf.Top,
        _ => null,
    };

    /// <summary>The missing half if it is on the portal already and only has to be read.</summary>
    [ObservableProperty]
    public partial SkylanderEntry? NextHalf { get; set; }

    /// <summary>Whether <paramref name="half"/> is the half that is missing.</summary>
    public bool IsMissing(SkylanderEntry? half) => MissingHalf is { } missing && half?.Half == missing;

    /// <summary>Whether both halves would be those of the same character.</summary>
    public bool IsSameCharacter(SkylanderEntry half) => _sessions[0].Half?.WholeBaseName == half.WholeBaseName;

    /// <summary>Completes the figure with the half that is missing.</summary>
    public void Add(FigureSession half)
    {
        _sessions.Insert(half.Half?.Half is SwapForceHalf.Top ? 0 : 1, half);
        half.Changed += Update;
        Update();
    }

    /// <summary>Takes one of two halves away.</summary>
    public void Remove(FigureSession half)
    {
        _sessions.Remove(half);
        half.Changed -= Update;
        half.Dispose();
        Update();
    }

    /// <summary>Goes back to the last saved state.</summary>
    public void Reset()
    {
        foreach (var session in _sessions.Where(session => session.HasChanges).ToList())
            session.Reset();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var session in _sessions)
        {
            session.Changed -= Update;
            session.Dispose();
        }
        (Editor as SwapForceEditorViewModel)?.Dispose();
    }

    private void Update()
    {
        if (_sessions[0].Half is null)
            (Info, Editor) = (_sessions[0].Info, _sessions[0].Editor);
        else
            UpdateHalves();
        HasChanges = _sessions.Exists(session => session.HasChanges);
    }

    private void UpdateHalves()
    {
        Info = (_sessions, NextHalf) switch
        {
            ([var top, var bottom], _) => _catalog.GetInfo(new SwapForceFigure(top.Half, bottom.Half), isCorrupted: top.Info.IsCorrupted || bottom.Info.IsCorrupted),
            ([var half], { } next) => _catalog.GetInfo(SwapForceFigure.From(half.Half!).With(next), half.Info.IsCorrupted),
            _ => _sessions[0].Info,
        };

        IReadOnlyList<SkyFileEditorViewModel?> editors = [.. _sessions.Select(session => session.Editor)];
        if (editors.SequenceEqual(_halfEditors))
            return;

        _halfEditors = editors;
        Editor = new SwapForceEditorViewModel([.. _sessions.Select(session => new SwapForceHalfViewModel(_catalog.GetHalfInfo(session.Half!), (SkylanderEditorViewModel)session.Editor!))]);
    }

    partial void OnNextHalfChanged(SkylanderEntry? value) => Update();

    partial void OnEditorChanged(FigureEditorViewModel? oldValue, FigureEditorViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.PropertyChanged -= OnEditorPropertyChanged;
        if (newValue is not null)
            newValue.PropertyChanged += OnEditorPropertyChanged;
        (oldValue as SwapForceEditorViewModel)?.Dispose();
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FigureEditorViewModel.Level))
            OnPropertyChanged(nameof(Details));
    }
}
