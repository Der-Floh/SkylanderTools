using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>An in-memory model of a SuperChargers vehicle's `.sky` save file.</summary>
public sealed partial class VehicleFile : SkyFile
{
    /// <summary>The highest level a vehicle can reach.</summary>
    public const int MaxLevel = 20;

    private const uint ShieldBits = 0b00_0001_1111;
    private const uint WeaponBits = 0b11_1110_0000;
    private const int ModMask = 0b1111;
    private const int PerformanceShift = 0;
    private const int SpecialtyShift = 4;
    private const int HornShift = 8;

    /// <summary>Total vehicle experience. Unlike Skylanders, this is a single self-contained value.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Level))]
    public partial uint Experience { get; set; }

    /// <summary>Cumulative time spent on the portal, in seconds.</summary>
    [ObservableProperty]
    public partial uint CumulativeSeconds { get; set; }

    /// <summary>Gearbits currency (capped at 33000 in game).</summary>
    [ObservableProperty]
    public partial ushort Gearbits { get; set; }

    /// <summary>Packed shield/weapon purchase bits; see <see cref="ShieldLevel"/>/<see cref="WeaponLevel"/>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShieldLevel), nameof(WeaponLevel))]
    public partial uint VehicleFlags { get; set; }

    /// <summary>Packed performance/specialty/horn mod bits; see <see cref="PerformanceMod"/>, <see cref="SpecialtyMod"/> and
    /// <see cref="Horn"/>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PerformanceMod), nameof(SpecialtyMod), nameof(Horn))]
    public partial ushort ModFlags { get; set; }

    /// <summary>The vehicle decoration id (see the spec's decoration table).</summary>
    [ObservableProperty]
    public partial byte Decoration { get; set; }

    /// <summary>The vehicle topper id (see the spec's topper table).</summary>
    [ObservableProperty]
    public partial byte Topper { get; set; }

    /// <summary>The vehicle neon id (see the spec's neon table).</summary>
    [ObservableProperty]
    public partial byte Neon { get; set; }

    /// <summary>The vehicle shout id (see the spec's shout table).</summary>
    [ObservableProperty]
    public partial byte Shout { get; set; }

    /// <summary>Bitfield of platforms this vehicle has been used on, in the 2011-era encoding.</summary>
    [ObservableProperty]
    public partial byte PlatformFlags2011 { get; set; }

    /// <summary>Bitfield of platforms this vehicle has been used on, in the 2013+ encoding.</summary>
    [ObservableProperty]
    public partial byte PlatformFlags2013 { get; set; }

    /// <summary>When this vehicle was last placed on the portal, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastPlaced { get; set; }

    /// <summary>When this vehicle was last reset, if known.</summary>
    [ObservableProperty]
    public partial DateTime? LastReset { get; set; }

    /// <summary>The level corresponding to <see cref="Experience"/>.</summary>
    public int Level => SkylanderLevels.GetLevel(Experience, SkylanderLevels.EarlyFigureGiantsExperienceCap);

    /// <summary>Purchased shield level (0-5), decoded from <see cref="VehicleFlags"/> bits 0-4.</summary>
    public int ShieldLevel => BitCounter.Count(VehicleFlags & ShieldBits);

    /// <summary>Purchased weapon level (0-5), decoded from <see cref="VehicleFlags"/> bits 5-9.</summary>
    public int WeaponLevel => BitCounter.Count(VehicleFlags & WeaponBits);

    /// <summary>The place of the performance mod in <see cref="VehicleMods.Performance"/>, stored in <see cref="ModFlags"/> bits 0-3.</summary>
    public int PerformanceMod
    {
        get => GetMod(PerformanceShift);
        set => SetMod(PerformanceShift, value);
    }

    /// <summary>The place of the specialty mod in <see cref="VehicleMods.Specialty"/>, stored in <see cref="ModFlags"/> bits 4-7.</summary>
    public int SpecialtyMod
    {
        get => GetMod(SpecialtyShift);
        set => SetMod(SpecialtyShift, value);
    }

    /// <summary>The place of the horn in <see cref="VehicleMods.Horn"/>, stored in <see cref="ModFlags"/> bits 8-11.</summary>
    public int Horn
    {
        get => GetMod(HornShift);
        set => SetMod(HornShift, value);
    }

    internal VehicleFile(byte[] rawData) : base(rawData) { }

    private int GetMod(int shift) => (ModFlags >> shift) & ModMask;

    private void SetMod(int shift, int mod) => ModFlags = (ushort)((ModFlags & ~(ModMask << shift)) | ((mod & ModMask) << shift));
}
