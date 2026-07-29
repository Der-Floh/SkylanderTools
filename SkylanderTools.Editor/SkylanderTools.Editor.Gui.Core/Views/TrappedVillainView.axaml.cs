using Avalonia.Controls;

namespace SkylanderTools.Editor.Gui.Core.Views;

/// <summary>The shared villain form (villain, evolved, nickname, hat, trinket) used for both a trap's
/// active villain and each cached one.</summary>
public sealed partial class TrappedVillainView : UserControl
{
    /// <summary>Creates the view.</summary>
    public TrappedVillainView()
    {
        InitializeComponent();
    }
}
