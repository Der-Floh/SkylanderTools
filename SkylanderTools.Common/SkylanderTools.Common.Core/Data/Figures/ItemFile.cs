namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a collectible item's `.sky` save file.</summary>
public sealed class ItemFile : SkyFile
{
    internal ItemFile(byte[] rawData) : base(rawData) { }
}
