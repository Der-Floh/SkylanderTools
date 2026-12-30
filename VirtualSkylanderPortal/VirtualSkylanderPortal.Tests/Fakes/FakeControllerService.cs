using SkylanderTools.Common.Controller;

namespace VirtualSkylanderPortal.Tests.Fakes;

internal sealed class FakeControllerService : IControllerService
{
    public event EventHandler<ControllerInput>? InputReceived;

    public ControllerButton OpenButton { get; set; }

    public string? UnavailableReason { get; init; }

    public void Perform(ControllerAction action, ControllerLayout layout = ControllerLayout.Xbox)
        => InputReceived?.Invoke(this, new ControllerInput(action, layout));

    public void Dispose() { }
}
