using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Service.SettingsServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The switch that adds the figures of earlier games to the list of every game, as all of them work in it.</summary>
/// <param name="settingsService">Remembers the choice.</param>
public sealed class OlderFiguresViewModel(ISettingsService settingsService) : ObservableObject
{
    public bool AreShown
    {
        get => settingsService.Current.Figures.ShowOlder;
        set => SetProperty(AreShown, value, settingsService, (service, areShown) => service.Change(settings => settings.Figures.ShowOlder = areShown));
    }
}
