using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Controller;

namespace SkylanderTools.Common.Avalonia.ViewModels;

/// <summary>The settings page, which both apps share. Every change takes effect at once.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly IAppearanceService _appearance;

    public SettingsViewModel(
        AppInfo app,
        FileTypeViewModel fileType,
        SetupViewModel setup,
        UpdateViewModel updates,
        IEnumerable<ISettingsSection> sections,
        ISettingsService settings,
        IAppearanceService appearance)
    {
        _settings = settings;
        _appearance = appearance;
        Sections = [.. sections];
        FileType = fileType;
        Setup = setup;
        Updates = updates;
        HasElementColors = app.HasElementColors;
        HasHats = app.HasHats;
        HasController = app.HasController;

        SelectedTheme = Find(Themes, settings.Current.Appearance.Theme);
        SelectedColors = Find(Colors, settings.Current.Appearance.Colors);
        SelectedHatDesign = Find(HatDesigns, settings.Current.Appearance.HatDesign);
        SelectedDensity = Find(Densities, settings.Current.Appearance.Density);
        SelectedScale = Find(Scales, settings.Current.Appearance.ScalePercent);
        RemembersWindow = settings.Current.Window.RememberPlacement;
        SelectedOpenButton = Find(OpenButtons, settings.Current.Controller.OpenButton);
    }

    /// <summary>The cards that only this app has.</summary>
    public IReadOnlyList<ISettingsSection> Sections { get; }

    public FileTypeViewModel FileType { get; }

    public SetupViewModel Setup { get; }

    public UpdateViewModel Updates { get; }

    public bool HasElementColors { get; }

    public bool HasHats { get; }

    public bool HasController { get; }

    public bool HasWindow { get; } = !OperatingSystem.IsBrowser();

    public IReadOnlyList<Choice<AppTheme>> Themes { get; } = [new("System", AppTheme.System), new("Light", AppTheme.Light), new("Dark", AppTheme.Dark)];

    public IReadOnlyList<Choice<AppColors>> Colors { get; } = [new("Teal", AppColors.Teal), new("Element", AppColors.Element)];

    public IReadOnlyList<Choice<HatDesign>> HatDesigns { get; } = [new("Newest", HatDesign.Newest), new("Original", HatDesign.Original)];

    public IReadOnlyList<Choice<UiDensity>> Densities { get; } = [new("Compact", UiDensity.Compact), new("Roomy", UiDensity.Roomy)];

    public IReadOnlyList<Choice<int>> Scales { get; } =
        [.. new[] { 80, 90, AppearanceSettings.DefaultScalePercent, 110, 125, 150, 175, 200 }.Select(percent => new Choice<int>($"{percent} %", percent))];

    public IReadOnlyList<Choice<ControllerButton>> OpenButtons { get; } =
        [new("Start", ControllerButton.Start), new("Select", ControllerButton.Select), new("Left stick", ControllerButton.LeftStick), new("Right stick", ControllerButton.RightStick)];

    [ObservableProperty]
    public partial Choice<AppTheme>? SelectedTheme { get; set; }

    [ObservableProperty]
    public partial Choice<AppColors>? SelectedColors { get; set; }

    [ObservableProperty]
    public partial Choice<HatDesign>? SelectedHatDesign { get; set; }

    [ObservableProperty]
    public partial Choice<UiDensity>? SelectedDensity { get; set; }

    [ObservableProperty]
    public partial Choice<int>? SelectedScale { get; set; }

    [ObservableProperty]
    public partial bool RemembersWindow { get; set; }

    /// <summary>The button of a controller that switches between the game and the app.</summary>
    [ObservableProperty]
    public partial Choice<ControllerButton>? SelectedOpenButton { get; set; }

    partial void OnSelectedThemeChanged(Choice<AppTheme>? value)
        => Apply(value, appearance => appearance.Theme, (appearance, theme) => appearance.Theme = theme);

    partial void OnSelectedColorsChanged(Choice<AppColors>? value)
        => Apply(value, appearance => appearance.Colors, (appearance, colors) => appearance.Colors = colors);

    partial void OnSelectedHatDesignChanged(Choice<HatDesign>? value)
        => Apply(value, appearance => appearance.HatDesign, (appearance, design) => appearance.HatDesign = design);

    partial void OnSelectedDensityChanged(Choice<UiDensity>? value)
        => Apply(value, appearance => appearance.Density, (appearance, density) => appearance.Density = density);

    partial void OnSelectedScaleChanged(Choice<int>? value)
        => Apply(value, appearance => appearance.ScalePercent, (appearance, percent) => appearance.ScalePercent = percent);

    partial void OnRemembersWindowChanged(bool value)
    {
        if (value != _settings.Current.Window.RememberPlacement)
            _settings.Change(settings => settings.Window.RememberPlacement = value);
    }

    partial void OnSelectedOpenButtonChanged(Choice<ControllerButton>? value)
    {
        if (value is not null && value.Value != _settings.Current.Controller.OpenButton)
            _settings.Change(settings => settings.Controller.OpenButton = value.Value);
    }

    private void Apply<T>(Choice<T>? choice, Func<AppearanceSettings, T> read, Action<AppearanceSettings, T> write)
    {
        if (choice is null || EqualityComparer<T>.Default.Equals(choice.Value, read(_settings.Current.Appearance)))
            return;

        _settings.Change(settings => write(settings.Appearance, choice.Value));
        _appearance.Apply(_settings.Current.Appearance);
    }

    private static Choice<T>? Find<T>(IReadOnlyList<Choice<T>> choices, T value)
        => choices.FirstOrDefault(choice => EqualityComparer<T>.Default.Equals(choice.Value, value));
}
