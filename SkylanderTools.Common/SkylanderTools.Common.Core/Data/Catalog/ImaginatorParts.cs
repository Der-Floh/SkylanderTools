using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>What a self-made Imaginator can be put together from, except for the weapons and powers of its battle class.</summary>
public sealed partial class ImaginatorParts : ObservableObject
{
    /// <summary>The heads.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Heads { get; set; } = [];

    /// <summary>The eyes.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Eyes { get; set; } = [];

    /// <summary>The ears.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Ears { get; set; } = [];

    /// <summary>The chests.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Chests { get; set; } = [];

    /// <summary>The arms.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Arms { get; set; } = [];

    /// <summary>The legs.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Legs { get; set; } = [];

    /// <summary>The tails.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Tails { get; set; } = [];

    /// <summary>The headgear.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Headgear { get; set; } = [];

    /// <summary>The backpacks and wings.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Backpacks { get; set; } = [];

    /// <summary>The shoulder guards.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> ShoulderGuards { get; set; } = [];

    /// <summary>The arm guards.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> ArmGuards { get; set; } = [];

    /// <summary>The leg guards.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> LegGuards { get; set; } = [];

    /// <summary>The powers of all elements.</summary>
    [ObservableProperty]
    public partial ObservableCollection<ElementalPowerEntry> ElementalPowers { get; set; } = [];

    /// <summary>The auras.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Auras { get; set; } = [];

    /// <summary>The first halves of a catchphrase.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> CatchphraseStarts { get; set; } = [];

    /// <summary>The second halves of a catchphrase.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> CatchphraseEnds { get; set; } = [];

    /// <summary>The voices.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Voices { get; set; } = [];

    /// <summary>The effects that change a voice.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> VoiceEffects { get; set; } = [];

    /// <summary>The sound effects.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> SoundEffects { get; set; } = [];

    /// <summary>The music.</summary>
    [ObservableProperty]
    public partial ObservableCollection<NamedCatalogEntry> Music { get; set; } = [];

    /// <summary>The colours as RGB codes. A figure stores the place of a colour in this list, starting with 1. With a 0, the part keeps
    /// the colour it comes with.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> Colors { get; set; } = [];
}
