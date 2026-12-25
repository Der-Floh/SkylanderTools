using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>Creates the editor panel that matches a figure.</summary>
public interface IFigureEditorFactory
{
    /// <summary>Creates the panel for <paramref name="file"/>, or returns <see langword="null"/> if this kind
    /// of figure has nothing to edit.</summary>
    /// <param name="file">The loaded figure.</param>
    FigureEditorViewModel? Create(SkyFile file);
}
