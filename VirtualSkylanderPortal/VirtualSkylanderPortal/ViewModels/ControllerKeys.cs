using SkylanderTools.Common.Controller;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>What is printed on the buttons that the app uses.</summary>
public sealed record ControllerKeys(string Confirm, string Exit, string NextVariant, string Edit, string SwapTop, string SwapBottom, string Previous, string Next)
{
    public static ControllerKeys For(ControllerLayout layout) => layout switch
    {
        ControllerLayout.PlayStation => new("×", "○", "□", "△", "L2", "R2", "L1", "R1"),
        ControllerLayout.Nintendo => new("B", "A", "Y", "X", "ZL", "ZR", "L", "R"),
        _ => new("A", "B", "X", "Y", "LT", "RT", "LB", "RB"),
    };
}
