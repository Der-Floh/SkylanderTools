using SkylanderTools.Common.Avalonia.Service.SetupServ;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>An app that was downloaded and can install itself.</summary>
internal sealed class FakeAppSetup : IAppSetup
{
    public string? Failure { get; init; }

    public bool CanInstall { get; private set; } = true;

    public bool IsInstalled { get; private set; }

    public string InstallFolder => "/home/test/.local/bin";

    public void Install()
    {
        if (Failure is not null)
            throw new IOException(Failure);
        (CanInstall, IsInstalled) = (false, true);
    }

    public void Uninstall() => IsInstalled = false;
}
