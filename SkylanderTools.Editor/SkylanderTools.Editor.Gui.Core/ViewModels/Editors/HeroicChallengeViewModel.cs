using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>One Heroic Challenge and whether the figure completed it.</summary>
/// <param name="figure">The figure under edit.</param>
/// <param name="challenge">The challenge to show.</param>
public sealed class HeroicChallengeViewModel(SkylanderFile figure, HeroicChallengeInfo challenge) : ObservableObject
{
    private readonly ulong _mask = 1UL << challenge.Bit;

    /// <summary>The name of the challenge.</summary>
    public string Name => challenge.Name;

    /// <summary>The picture of the figure that unlocks the challenge.</summary>
    public string IconPath => challenge.IconPath;

    /// <summary>Whether the challenge is completed.</summary>
    public bool IsComplete
    {
        get => (figure.HeroicChallenges & _mask) != 0;
        set
        {
            if (value == IsComplete)
                return;

            figure.HeroicChallenges ^= _mask;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Status));
        }
    }

    /// <summary>The completion as text.</summary>
    public string Status => IsComplete ? "Complete" : "Incomplete";
}
