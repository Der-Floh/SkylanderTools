namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a trap's `.sky` save file.</summary>
public sealed class TrapFile : SkyFile
{
    internal TrapFile(byte[] rawData) : base(rawData) { }
}
