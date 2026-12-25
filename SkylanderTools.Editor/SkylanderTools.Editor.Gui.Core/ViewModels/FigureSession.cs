using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>Remembers where the loaded figure came from and how it was last saved.</summary>
/// <param name="serializer">Tells whether an edit changes the saved bytes.</param>
internal sealed class FigureSession(ISkyFileSerializer serializer)
{
    private SkyFile? _savedFigure;
    private byte[] _savedDump = [];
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

    /// <summary>Remembers the current state of <paramref name="figure"/> as the saved one.</summary>
    public void MarkSaved(SkyFile figure)
    {
        _savedFigure = figure.Clone();
        _savedDump = GetContent(figure);
    }

    /// <summary>Forgets the figure.</summary>
    public void Clear()
    {
        Location = null;
        _savedFigure = null;
    }

    /// <summary>Whether saving <paramref name="figure"/> would change the file.</summary>
    public bool HasChanges(SkyFile? figure)
        => figure is not null && _savedFigure is not null && !GetContent(figure).AsSpan().SequenceEqual(_savedDump);

    /// <summary>Creates a copy of the figure as it was last saved.</summary>
    public SkyFile? RestoreSaved() => _savedFigure?.Clone();

    private byte[] GetContent(SkyFile figure) => serializer.Serialize(figure, SkyFileFormat.Plain);
}
