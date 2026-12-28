using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>A battle class of Imaginators, with the weapons and powers that go with it. "None" and "Kaos" have none.</summary>
public sealed partial class BattleClassEntry : ObservableObject
{
    /// <summary>The value stored on the figure for this class.</summary>
    [ObservableProperty]
    public partial int Id { get; set; }

    /// <summary>The name of the class.</summary>
    [JsonPropertyName("name")]
    [ObservableProperty]
    public partial string? DisplayName { get; set; }

    /// <summary>The weapon that a new Imaginator of this class gets.</summary>
    [ObservableProperty]
    public partial int StartWeapon { get; set; }

    /// <summary>The weapon that every Imaginator of this class stores for the second hand, or <see langword="null"/> if it has none.</summary>
    [ObservableProperty]
    public partial int? StartSecondaryWeapon { get; set; }

    /// <summary>The Weapon Power that a new Imaginator of this class gets.</summary>
    [ObservableProperty]
    public partial int StartWeaponPower { get; set; }

    /// <summary>The Secret Technique that a new Imaginator of this class gets.</summary>
    [ObservableProperty]
    public partial int StartSecretTechnique { get; set; }

    /// <summary>The weapons of this class.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Weapons { get; set; } = [];

    /// <summary>The Weapon Powers of this class.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> WeaponPowers { get; set; } = [];

    /// <summary>The Secret Techniques of this class.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> SecretTechniques { get; set; } = [];

    /// <inheritdoc/>
    public override string ToString() => DisplayName ?? $"#{Id}";
}
