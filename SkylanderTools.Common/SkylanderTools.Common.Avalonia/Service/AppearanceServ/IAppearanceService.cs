using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Common.Avalonia.Service.AppearanceServ;

/// <summary>Gives the running app the look that the user chose.</summary>
public interface IAppearanceService
{
    /// <summary>Raised when <see cref="Scale"/> changed.</summary>
    event EventHandler? ScaleChanged;

    /// <summary>Raised when <see cref="HatDesign"/> changed.</summary>
    event EventHandler? HatDesignChanged;

    /// <summary>The factor the interface is scaled by, which is 1 at 100 %.</summary>
    double Scale { get; }

    /// <summary>Which pictures the hats have.</summary>
    HatDesign HatDesign { get; }

    void Apply(AppearanceSettings settings);

    /// <summary>Tells which element's colours to take while the user chose <see cref="AppColors.Element"/>.</summary>
    void SetElement(SkylanderElement? element);
}
