namespace SkylanderTools.Common.Core.Data;

/// <summary>Common identity fields shared by every catalog entry type (Skylanders, hats, items, etc.).</summary>
public interface ISkyCatalogEntry : ICloneable
{
    /// <summary>The physical NFC character id, shared across variants of the same figure.</summary>
    int? Id { get; }

    /// <summary>The display name shown to the user.</summary>
    string? DisplayName { get; }

    /// <summary>The game this entry belongs to.</summary>
    SkylanderGame? Game { get; }
}
