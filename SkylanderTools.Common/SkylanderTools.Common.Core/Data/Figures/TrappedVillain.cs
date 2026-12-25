using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Figures;

/// <summary>A single villain stored inside a trap - either the currently-trapped one or a cached
/// previously-trapped one.</summary>
public sealed partial class TrappedVillain : ObservableObject
{
    /// <summary>The most characters a nickname can have.</summary>
    public const int MaxNicknameLength = 16;

    /// <summary>The villain type id (0 = empty slot).</summary>
    [ObservableProperty]
    public partial byte VillainId { get; set; }

    /// <summary>Whether this villain is evolved.</summary>
    [ObservableProperty]
    public partial bool Evolved { get; set; }

    /// <summary>The villain's equipped hat id.</summary>
    [ObservableProperty]
    public partial byte Hat { get; set; }

    /// <summary>The villain's equipped trinket id.</summary>
    [ObservableProperty]
    public partial byte Trinket { get; set; }

    /// <summary>The villain's custom nickname, if set.</summary>
    [ObservableProperty]
    public partial string? Nickname { get; set; }

    /// <summary>Whether this slot holds an actual villain.</summary>
    public bool IsEmpty => VillainId == 0;

    /// <summary>Creates a deep copy of this villain.</summary>
    public TrappedVillain Clone() => new()
    {
        VillainId = VillainId,
        Evolved = Evolved,
        Hat = Hat,
        Trinket = Trinket,
        Nickname = Nickname,
    };

    /// <summary>Overwrites this villain's fields with another's, in place (raising change notifications
    /// so bound views refresh).</summary>
    public void CopyFrom(TrappedVillain source)
    {
        VillainId = source.VillainId;
        Evolved = source.Evolved;
        Hat = source.Hat;
        Trinket = source.Trinket;
        Nickname = source.Nickname;
    }
}
