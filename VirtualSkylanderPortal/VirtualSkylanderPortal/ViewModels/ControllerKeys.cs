using SkylanderTools.Common.Controller;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>What is printed on the buttons that the app uses.</summary>
public sealed record ControllerKeys(string Confirm, string Exit, string NextVariant, string SwapHalf, string PreviousGame, string NextGame)
{
    public static ControllerKeys For(ControllerLayout layout) => layout switch
    {
        ControllerLayout.PlayStation => new("×", "○", "□", "△", "L1", "R1"),
        ControllerLayout.Nintendo => new("B", "A", "Y", "X", "L", "R"),
        _ => new("A", "B", "X", "Y", "LB", "RB"),
    };
}
