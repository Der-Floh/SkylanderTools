using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Editor.Tests.Fakes;

internal sealed class FakeAppearanceService : IAppearanceService
{
    public event EventHandler? ScaleChanged { add { } remove { } }

    public double Scale => 1;

    public SkylanderElement? Element { get; private set; }

    public void Apply(AppearanceSettings settings) { }

    public void SetElement(SkylanderElement? element) => Element = element;
}
