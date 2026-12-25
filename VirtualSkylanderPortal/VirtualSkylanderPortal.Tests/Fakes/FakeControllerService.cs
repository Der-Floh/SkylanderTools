using SkylanderTools.Common.Controller;

namespace VirtualSkylanderPortal.Tests.Fakes;

internal sealed class FakeControllerService : IControllerService
{
    public event EventHandler<ControllerAction>? ActionPerformed;

    public string? UnavailableReason { get; init; }

    public void Perform(ControllerAction action) => ActionPerformed?.Invoke(this, action);

    public void Dispose() { }
}
