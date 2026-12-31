using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <summary>Knows how far the figures of the app have come, and who is inside of them. Only for the UI thread.</summary>
public interface IFigureContentService
{
    /// <summary>Raised when there are other files than before, or when they tell something else.</summary>
    event Action? Changed;

    /// <summary>Looks into the file of a figure.</summary>
    /// <param name="chip">The figure, which has to be one of the app.</param>
    /// <returns>What the file tells, or <see langword="null"/> if the figure was never used.</returns>
    FigureProgress? Get(FigureChip chip);

    /// <summary>Looks into the files of figures again, which the game or the user may have changed.</summary>
    /// <param name="chips">The figures.</param>
    void Refresh(IEnumerable<FigureChip> chips);

    /// <summary>Looks for files that were added, changed or deleted, by whomever.</summary>
    Task RefreshAsync();
}
