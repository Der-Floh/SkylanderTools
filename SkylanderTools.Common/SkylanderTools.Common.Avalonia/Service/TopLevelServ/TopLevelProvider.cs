using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Service.TopLevelServ;

/// <inheritdoc cref="ITopLevelProvider"/>
public sealed class TopLevelProvider : ITopLevelProvider
{
    private TopLevel? _topLevel;

    /// <inheritdoc/>
    public void SetTopLevel(TopLevel topLevel) => _topLevel = topLevel;

    /// <inheritdoc/>
    public TopLevel GetTopLevel()
        => _topLevel ?? throw new InvalidOperationException(
            "TopLevel has not been initialized. Ensure SetTopLevel is called after the root view is attached.");

    /// <inheritdoc/>
    public void ActivateMainWindow()
    {
        if (_topLevel is not Window window)
            return;

        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        window.Activate();
    }
}
