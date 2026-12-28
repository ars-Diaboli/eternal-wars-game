using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>A sound the game plays for something that happened (ADR-486). Each has a file, or a made-up stand-in until it has one.</summary>
public enum SoundCue
{
    // The adventure map
    Step,
    Coins,
    Pickup,
    Chest,
    Artifact,
    Flag,
    Build,
    Recruit,
    LevelUp,
    Learn,
    Dig,
    Teleport,
    MapSpell,
    Visit,
    Hire,
    DayStart,
    WeekStart,
    TurnStart,

    // Battle
    BattleStart,
    Strike,
    Shot,
    Death,
    Heal,
    Morale,
    FireSpell,
    WaterSpell,
    AirSpell,
    EarthSpell,
    Spell,
    Resisted,
    Victory,
    Defeat,

    // The game
    GameWon,
    GameLost,

    // The screens
    Click,
    Hover,
    Open,
    Close,
    Refused,
}

/// <summary>Which music plays (ADR-486): the front-end picks it by the screen shown.</summary>
public enum MusicMood
{
    Menu,
    Adventure,
    Underground,
    Town,
    Battle,
    Victory,
    Defeat,
}

/// <summary>
/// The sound a rules event makes (ADR-486), heard by everyone outside the rules: the front-end's audio director plays it where it is heard (a
/// step only in sight, a battle only for its sides). Engine-free, so it is tested. <c>ours</c> says whether a player plays at this screen (a won
/// battle or game sounds of victory for them, of defeat for the others).
/// </summary>
public static class SoundCues
{
    /// <summary>The cue of <paramref name="e"/>, or null when it makes no sound.</summary>
    public static SoundCue? Of(IEvent e, GameState state, Func<Common.PlayerId, bool> ours) => e switch
    {
        HeroMoved => SoundCue.Step,
        HeroTeleported => SoundCue.Teleport,
        ResourcePileCollected { Resource: Economy.ResourceType.Gold } => SoundCue.Coins,
        ResourcePileCollected => SoundCue.Pickup,
        LootFound => SoundCue.Chest,
        PandorasBoxOpened => SoundCue.Chest,
        ArtifactGained => SoundCue.Artifact,
        ObjectOwnerChanged { Current: not null } => SoundCue.Flag,
        TownBuilt or DwellingBuilt => SoundCue.Build,
        CreaturesRecruited or CreaturesRecruitedMany => SoundCue.Recruit,
        HeroLeveledUp => SoundCue.LevelUp,
        SpellsLearned or HeroSpellsChanged or WarcriesLearned => SoundCue.Learn,
        HoleDug => SoundCue.Dig,
        AdventureSpellCast => SoundCue.MapSpell,
        MapObjectVisited => SoundCue.Visit,
        HeroHired or HeroFreed => SoundCue.Hire,
        WeekStarted => SoundCue.WeekStart,
        DayStarted => SoundCue.DayStart,
        TurnStarted turn when ours(turn.Player) => SoundCue.TurnStart,

        BattleStarted => SoundCue.BattleStart,
        BattleUnitAttacked { Kind: BattleAttackKind.Ranged or BattleAttackKind.RangedRetaliation } => SoundCue.Shot,
        BattleUnitAttacked => SoundCue.Strike,
        BattleUnitDied => SoundCue.Death,
        BattleUnitHealed or BattleUnitRevived or BattleUnitReborn => SoundCue.Heal,
        BattleMoraleTriggered => SoundCue.Morale,
        BattleSpellCast cast => SpellCue(state, cast.Spell),
        BattleSpellResisted => SoundCue.Resisted,
        BattleEnded ended => BattleOutcome(ended, state, ours),

        GameEnded ended => ended.Winners.Any(ours) ? SoundCue.GameWon : SoundCue.GameLost,
        _ => null,
    };

    /// <summary>The cue of a spell by its element: fire crackles, water splashes, air whistles, earth rumbles; others shimmer.</summary>
    public static SoundCue SpellCue(GameState state, Common.SpellId spell) =>
        state.Spells.TryGet(spell, out var definition)
            ? definition.Element switch
            {
                SpellElement.Fire => SoundCue.FireSpell,
                SpellElement.Water => SoundCue.WaterSpell,
                SpellElement.Air => SoundCue.AirSpell,
                SpellElement.Earth => SoundCue.EarthSpell,
                _ => SoundCue.Spell,
            }
            : SoundCue.Spell;

    /// <summary>The cues of the screens, not of the rules (the front-end plays them on its own).</summary>
    public static bool IsInterface(SoundCue cue) => cue is SoundCue.Click or SoundCue.Hover or SoundCue.Open or SoundCue.Close or SoundCue.Refused;

    /// <summary>The cues of a battle (heard only while its scene is shown).</summary>
    public static bool IsBattle(SoundCue cue) => cue is >= SoundCue.BattleStart and <= SoundCue.Defeat;

    /// <summary>The file name of a cue, without the folder or extension: <c>fire-spell</c> for <see cref="SoundCue.FireSpell"/>.</summary>
    public static string FileName(SoundCue cue) => Kebab(cue.ToString());

    /// <summary>The file name of a music mood: <c>adventure</c>; a mood may have several files, <c>adventure-2</c> and on.</summary>
    public static string FileName(MusicMood mood) => Kebab(mood.ToString());

    /// <summary>The file name of an ambient loop: <c>meadow</c>.</summary>
    public static string FileName(AmbienceBed bed) => Kebab(bed.ToString());

    // The victory sounds for the side a player of this screen fought on (or, watching, for the winner); defeat for the loser.
    private static SoundCue BattleOutcome(BattleEnded ended, GameState state, Func<Common.PlayerId, bool> ours)
    {
        var winner = state.Chronicle.OwnerOf(ended.Winner, state.SlotPlayer);
        var loser = state.Chronicle.OwnerOf(ended.Winner.Opponent(), state.SlotPlayer);
        return loser is { } l && ours(l) && !(winner is { } w && ours(w)) ? SoundCue.Defeat : SoundCue.Victory;
    }

    private static string Kebab(string name) =>
        string.Concat(name.Select((c, i) => char.IsUpper(c) && i > 0 ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
