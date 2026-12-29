using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>A figure that is open. There can be several of them while Portal Mode is on, each with changes of its own.</summary>
public sealed partial class OpenFigureViewModel : ObservableObject, IDisposable
{
    /// <param name="session">The content of the figure.</param>
    public OpenFigureViewModel(FigureSession session)
    {
        Session = session;
        Info = session.Info;
        Editor = session.Editor;
        session.Changed += Update;
    }

    /// <summary>The content of the figure.</summary>
    public FigureSession Session { get; }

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

    /// <summary>Goes back to the last saved state.</summary>
    public void Reset() => Session.Reset();

    /// <inheritdoc/>
    public void Dispose()
    {
        Session.Changed -= Update;
        Session.Dispose();
    }

    private void Update()
    {
        Info = Session.Info;
        Editor = Session.Editor;
        HasChanges = Session.HasChanges;
    }

    partial void OnEditorChanged(FigureEditorViewModel? oldValue, FigureEditorViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.PropertyChanged -= OnEditorPropertyChanged;
        if (newValue is not null)
            newValue.PropertyChanged += OnEditorPropertyChanged;
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FigureEditorViewModel.Level))
            OnPropertyChanged(nameof(Details));
    }
}
