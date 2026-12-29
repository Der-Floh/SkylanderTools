using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>Creates the editor that matches a figure.</summary>
public interface IFigureEditorFactory
{
    /// <summary>Creates the editor for <paramref name="file"/>, or returns <see langword="null"/> if this kind
    /// of figure has nothing to edit.</summary>
    /// <param name="file">The loaded figure.</param>
    SkyFileEditorViewModel? Create(SkyFile file);
}
