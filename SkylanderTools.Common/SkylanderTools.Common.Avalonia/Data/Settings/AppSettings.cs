namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public AppearanceSettings Appearance { get; set; } = new();
    public WindowSettings Window { get; set; } = new();
    public UpdateSettings Update { get; set; } = new();
    public SetupSettings Setup { get; set; } = new();
    public ControllerSettings Controller { get; set; } = new();
    public FigureSettings Figures { get; set; } = new();
    public PortalPlacement Portal { get; set; } = new();
}
