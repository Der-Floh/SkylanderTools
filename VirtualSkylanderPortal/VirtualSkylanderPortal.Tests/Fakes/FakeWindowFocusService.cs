using SkylanderTools.Common.Avalonia.Service.FocusServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>An app and a game that share the focus.</summary>
internal sealed class FakeWindowFocusService : IWindowFocusService
{
    public event EventHandler? Lost;

    public bool HasFocus { get; private set; } = true;

    public void Take() => HasFocus = true;

    public void Return() => Leave();

    /// <summary>Goes to the game, as with a click on its window.</summary>
    public void Leave()
    {
        HasFocus = false;
        Lost?.Invoke(this, EventArgs.Empty);
    }
}
