using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a vehicle's `.sky` save file.</summary>
public sealed partial class VehicleFile : SkyFile
{
    /// <summary>Gold currently held.</summary>
    [ObservableProperty]
    public partial ushort Gold { get; set; }

    internal VehicleFile(byte[] rawData) : base(rawData) { }
}
