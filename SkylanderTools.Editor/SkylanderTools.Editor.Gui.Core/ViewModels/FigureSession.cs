using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>Remembers where the open figure came from and how it was last saved.</summary>
internal sealed class FigureSession : IDisposable
{
    private readonly ISkyFileSerializer _serializer;
    private SkyFile _savedFigure;
    private byte[] _savedContent;
    private FigureLocation? _location;

    /// <summary>Where the figure was loaded from or saved to, or <see langword="null"/> if it isn't a file.</summary>
    public FigureLocation? Location
    {
        get => _location;
        set
        {
            if (!ReferenceEquals(_location?.File, value?.File))
                _location?.File?.Dispose();
            _location = value;
        }
    }

    /// <summary>Starts with a figure that was just loaded.</summary>
    /// <param name="serializer">Tells whether an edit changes the saved bytes.</param>
    /// <param name="figure">The loaded figure.</param>
    /// <param name="location">Where the figure was loaded from, or <see langword="null"/> if it isn't a file.</param>
    public FigureSession(ISkyFileSerializer serializer, SkyFile figure, FigureLocation? location)
    {
        _serializer = serializer;
        _savedFigure = figure.Clone();
        _savedContent = GetContent(figure);
        _location = location;
    }

    /// <summary>Remembers a successful save.</summary>
    /// <param name="snapshot">The state of the figure that was saved.</param>
    /// <param name="dump">The bytes it was saved as.</param>
    public void MarkSaved(SkyFile snapshot, byte[] dump)
    {
        _serializer.ContinueFrom(snapshot, dump);
        _savedFigure = snapshot;
        _savedContent = GetContent(snapshot);
    }

    /// <summary>Whether <paramref name="figure"/> differs from its saved state.</summary>
    public bool HasChanges(SkyFile figure) => !GetContent(figure).AsSpan().SequenceEqual(_savedContent);

    /// <summary>Creates a copy of the figure as it was last saved.</summary>
    public SkyFile RestoreSaved() => _savedFigure.Clone();

    /// <inheritdoc/>
    public void Dispose() => Location = null;

    private byte[] GetContent(SkyFile figure) => _serializer.Serialize(figure, SkyFileFormat.Plain);
}
