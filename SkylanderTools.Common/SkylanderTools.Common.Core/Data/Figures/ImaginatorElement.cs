namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>The element that Imaginators store for a 3D-printed Imaginator. Creation Crystals leave it at
/// <see cref="None"/>, because the crystal itself decides their element.</summary>
public enum ImaginatorElement : byte
{
    /// <summary>No element is stored.</summary>
    None,

    /// <summary>The Earth element.</summary>
    Earth,

    /// <summary>The Water element.</summary>
    Water,

    /// <summary>The Air element.</summary>
    Air,

    /// <summary>The Fire element.</summary>
    Fire,

    /// <summary>The Life element.</summary>
    Life,

    /// <summary>The Undead element.</summary>
    Undead,

    /// <summary>The Magic element.</summary>
    Magic,

    /// <summary>The Tech element.</summary>
    Tech,

    /// <summary>The Light element.</summary>
    Light,

    /// <summary>The Dark element.</summary>
    Dark,

    /// <summary>The Kaos element.</summary>
    Kaos,
}
