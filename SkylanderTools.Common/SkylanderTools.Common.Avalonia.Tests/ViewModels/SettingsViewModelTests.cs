using Avalonia.Headless.XUnit;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.ViewModels;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.ViewModels;

public sealed class SettingsViewModelTests
{
    [AvaloniaFact]
    public void TheHatDesign_IsStoredAndTakesEffectAtOnce()
    {
        using var services = TestServices.Create();
        var viewModel = services.GetRequiredService<SettingsViewModel>();
        var appearance = services.GetRequiredService<IAppearanceService>();
        var changes = 0;
        appearance.HatDesignChanged += (_, _) => changes++;
        Assert.Equal(HatDesign.Newest, viewModel.SelectedHatDesign?.Value);

        viewModel.SelectedHatDesign = viewModel.HatDesigns.Single(choice => choice.Value == HatDesign.Original);
        viewModel.SelectedColors = viewModel.Colors.Single(choice => choice.Value == AppColors.Element);

        Assert.Equal(HatDesign.Original, services.GetRequiredService<ISettingsService>().Current.Appearance.HatDesign);
        Assert.Equal(HatDesign.Original, appearance.HatDesign);
        Assert.Equal(1, changes);
    }
}
