namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>The parts and sounds that every self-made Imaginator can have.</summary>
public sealed record ImaginatorOptions(
    IReadOnlyList<FigureOption> Heads,
    IReadOnlyList<FigureOption> Eyes,
    IReadOnlyList<FigureOption> Ears,
    IReadOnlyList<FigureOption> Chests,
    IReadOnlyList<FigureOption> Arms,
    IReadOnlyList<FigureOption> Legs,
    IReadOnlyList<FigureOption> Tails,
    IReadOnlyList<FigureOption> Headgear,
    IReadOnlyList<FigureOption> Backpacks,
    IReadOnlyList<FigureOption> ShoulderGuards,
    IReadOnlyList<FigureOption> ArmGuards,
    IReadOnlyList<FigureOption> LegGuards,
    IReadOnlyList<FigureOption> Auras,
    IReadOnlyList<FigureOption> CatchphraseStarts,
    IReadOnlyList<FigureOption> CatchphraseEnds,
    IReadOnlyList<FigureOption> Voices,
    IReadOnlyList<FigureOption> VoiceEffects,
    IReadOnlyList<FigureOption> SoundEffects,
    IReadOnlyList<FigureOption> Music,
    IReadOnlyList<FigureOption> Colors);

/// <summary>The weapons and powers that a battle class can have.</summary>
public sealed record BattleClassOptions(
    IReadOnlyList<FigureOption> Weapons,
    IReadOnlyList<FigureOption> WeaponPowers,
    IReadOnlyList<FigureOption> SecretTechniques);
