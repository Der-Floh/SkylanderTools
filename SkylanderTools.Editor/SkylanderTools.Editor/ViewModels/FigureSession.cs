using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Service.FigureFileServ;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>The content of a chip that is open: its editor, where it came from and how it was last saved.</summary>
public sealed class FigureSession : IDisposable
{
    private readonly ISkyFileSerializer _serializer;
    private readonly IFigureCatalogService _catalog;
    private readonly IFigureEditorFactory _editorFactory;
    private SkyFile _savedFigure;
    private byte[] _savedContent;
    private FigureLocation? _location;

    /// <summary>Raised when the figure was edited, saved or reset.</summary>
    public event Action? Changed;

    /// <summary>The figure under edit.</summary>
    public SkyFile Figure { get; private set; }

    /// <summary>The identity of the figure.</summary>
    public FigureInfo Info { get; private set; }

    /// <summary>The editor of the figure, or <see langword="null"/> if it has nothing to edit.</summary>
    public SkyFileEditorViewModel? Editor { get; private set; }

    /// <summary>The catalog entry of a half of a SWAP Force figure, or <see langword="null"/> for all other figures.</summary>
    public SkylanderEntry? Half => Figure.Entry is SkylanderEntry { Half: not null } half && Editor is not null ? half : null;

    /// <summary>The figure on the portal that the content was read from, or <see langword="null"/> if it is from a file.</summary>
    public PortalFigure? PortalFigure { get; }

    /// <summary>The file the figure was loaded from or saved to, or <see langword="null"/> if there is none.</summary>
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

    /// <summary>Whether the figure differs from its last saved state.</summary>
    public bool HasChanges { get; private set; }

    /// <summary>Opens the content of a file.</summary>
    public FigureSession(ISkyFileSerializer serializer, IFigureCatalogService catalog, IFigureEditorFactory editorFactory, FigureFile file)
        : this(serializer, catalog, editorFactory, file.Dump) => _location = file.Location;

    /// <summary>Opens the content of a figure on the portal.</summary>
    public FigureSession(ISkyFileSerializer serializer, IFigureCatalogService catalog, IFigureEditorFactory editorFactory, PortalFigure figure)
        : this(serializer, catalog, editorFactory, figure.Dump) => PortalFigure = figure;

    private FigureSession(ISkyFileSerializer serializer, IFigureCatalogService catalog, IFigureEditorFactory editorFactory, byte[] dump)
    {
        _serializer = serializer;
        _catalog = catalog;
        _editorFactory = editorFactory;
        Figure = serializer.Deserialize(dump);
        Info = catalog.GetInfo(Figure);
        Editor = CreateEditor();
        _savedFigure = Figure.Clone();
        _savedContent = GetContent(Figure);
    }

    /// <summary>Whether the content was read from <paramref name="figure"/>.</summary>
    public bool IsFrom(PortalFigure figure) => PortalFigure == figure;

    /// <summary>Creates the copy of the figure to save.</summary>
    public SkyFile CreateSnapshot() => Editor?.CreateSnapshot() ?? Figure.Clone();

    /// <summary>Remembers a successful save. Whatever was edited in the meantime still counts as a change.</summary>
    /// <param name="snapshot">The state of the figure that was saved.</param>
    /// <param name="dump">The bytes it was saved as.</param>
    public void MarkSaved(SkyFile snapshot, byte[] dump)
    {
        _serializer.ContinueFrom(snapshot, dump);
        _savedFigure = snapshot;
        _savedContent = GetContent(snapshot);

        _serializer.ContinueFrom(Figure, dump);
        Editor?.HandleSaved(snapshot);
        Info = _catalog.GetInfo(Figure);
        Update();
    }

    /// <summary>Goes back to the last saved state, with a new editor.</summary>
    public void Reset()
    {
        CloseEditor();
        Figure = _savedFigure.Clone();
        Info = _catalog.GetInfo(Figure);
        Editor = CreateEditor();
        Update();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        CloseEditor();
        Location = null;
    }

    private SkyFileEditorViewModel? CreateEditor()
    {
        var editor = _editorFactory.Create(Figure);
        if (editor is not null)
            editor.Changed += Update;
        return editor;
    }

    private void CloseEditor()
    {
        if (Editor is null)
            return;

        Editor.Changed -= Update;
        (Editor as IDisposable)?.Dispose();
    }

    private void Update()
    {
        HasChanges = !GetContent(Figure).AsSpan().SequenceEqual(_savedContent);
        Changed?.Invoke();
    }

    private byte[] GetContent(SkyFile figure) => _serializer.Serialize(figure, SkyFileFormat.Plain);
}
