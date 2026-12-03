namespace EternalWars.Core.Domain.Game;

public enum FogMode
{
    /// <summary>HoMM3: once explored, terrain, objects and units stay visible.</summary>
    PermanentReveal,

    /// <summary>
    /// Terrain and objects stay revealed once explored, but other players' units are only visible
    /// while their tile is in sight of one of your observers (heroes, owned mines).
    /// </summary>
    ShroudWithRefog,
}

/// <summary>
/// The game's difficulty (ADR-063, ADR-225; HoMM3's five steps): how rich the players start and what the score counts. Chosen when a game is
/// configured; a map may name its own (<see cref="ScenarioRules.Difficulty"/>). Before map v41, saves v5 and ranking v2 the levels were named one
/// step lower (Beginner … Expert); the readers map the old names.
/// </summary>
public enum Difficulty
{
    Easy,
    Normal,
    Hard,
    Expert,
    Master,
}

/// <summary>Starting resources per <see cref="Difficulty"/> (draft numbers; the hardest is the designer's, the rest are on a HoMM3-like scale).</summary>
public static class StartingResources
{
    public static Economy.ResourceSet For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => new(Gold: 10_000, Lumber: 30, Ore: 30, Crystal: 10, Mercury: 10, Sulfur: 10),
        Difficulty.Normal => new(Gold: 7_500, Lumber: 20, Ore: 20, Crystal: 6, Mercury: 6, Sulfur: 6),
        Difficulty.Hard => new(Gold: 5_000, Lumber: 15, Ore: 15, Crystal: 3, Mercury: 3, Sulfur: 3),
        Difficulty.Expert => new(Gold: 3_500, Lumber: 12, Ore: 12, Crystal: 1, Mercury: 1, Sulfur: 1),
        _ => new(Gold: 2_500, Lumber: 10, Ore: 10),
    };
}

/// <summary>Rules chosen when a game is created (not part of the map file).</summary>
/// <param name="FogMode">How exploration and unit visibility work.</param>
/// <param name="RefogMargin">
/// <see cref="FogMode.ShroudWithRefog"/> only: hysteresis in tiles. A tile comes into sight within an
/// observer's scouting radius, but only drops out of sight once every observer is farther than
/// scouting radius + margin, so units at the edge of vision don't flicker in and out.
/// </param>
/// <param name="Seed">
/// Seed of the game's <see cref="Common.GameRandom"/>. Together with the map and the command log it fully
/// determines the game (replays). Front-ends pick a random seed; tests use the default.
/// </param>
/// <param name="Difficulty">
/// Every player starts with the <see cref="StartingResources"/> of this level; null keeps what the players hold (a map file gives
/// none; the new-game screen always sends a level, ADR-227).
/// </param>
/// <param name="TurnTimerMinutes">
/// The turn timer (ADR-091): a human player's turn lasts this many minutes (1 to <see cref="Turns.TurnTimer.MaxMinutes"/>); null is off. The
/// clock is the front-end's (<see cref="Turns.TurnTimer"/>); what it does is ordinary commands in the log, so replays need no clock.
/// </param>
public sealed record GameOptions(
    FogMode FogMode = FogMode.PermanentReveal, int RefogMargin = 2, ulong Seed = 1, Difficulty? Difficulty = null, int? TurnTimerMinutes = null)
{
    public static GameOptions Default { get; } = new();

    /// <summary>
    /// The values a campaign carries in from the last map (EVT-1 f, FLOW-1): the map's variables "taken from the last map" start with them
    /// (<see cref="MapEvents.MapEventSet.TakenVariables"/>); other names are ignored. Null (a single game) carries nothing. Kept in the record, so
    /// a replay starts the same.
    /// </summary>
    public IReadOnlyDictionary<string, int>? CampaignVariables { get; init; }

    /// <summary>
    /// The heroes a campaign carries in from the last map (ADR-241): when the game starts each becomes the campaign person's hero of its roster hero,
    /// else a hero placeholder of the person's (<see cref="Campaigns.CampaignRules"/>). Null (a single game) carries none. Kept in the record, so a
    /// replay starts the same.
    /// </summary>
    public IReadOnlyList<Campaigns.CarriedHero>? CarriedHeroes { get; init; }

    /// <summary>
    /// The faction each player chose at setup, by player number (ADR-126): its random towns become that town type and its hero placeholders heroes
    /// of it. A player not listed (or with an unknown town id) gets a faction drawn when the game starts. Null = nobody chose.
    /// </summary>
    public IReadOnlyDictionary<int, Common.TownTypeId>? StartTowns { get; init; }

    /// <summary>
    /// The colour each player chose at setup, by player number (ADR-225): 0 … <see cref="Players.Player.ColourCount"/> − 1 (<see cref="Players.Player.Colour"/>).
    /// A player not listed, or with a colour out of range, keeps its number's. Null = nobody chose.
    /// </summary>
    public IReadOnlyDictionary<int, int>? Colours { get; init; }

    /// <summary>
    /// The simultaneous first week (MP-2, ADR-098, ADR-197): on a map with a start zone for every person, the people play each day of the first
    /// week (of a tournament, every day before its battle, ADR-366) at once, the computer players after them, until a conflict has the day played
    /// again turn by turn (<see cref="Commands.PlayTurnByTurnCommand"/>) and every day after it. A LAN host's choice (a LAN tournament's always); false plays every day turn by turn.
    /// </summary>
    public bool SimultaneousFirstWeek { get; init; }

    /// <summary>
    /// The colour played on the LAN host's computer (ADR-197): while several turns are open at once it is the current player as long as its turn is,
    /// so the host's screen is its player's. Null: the first open turn is.
    /// </summary>
    public Common.PlayerId? HostPlayer { get; init; }

    /// <summary>
    /// A tournament's length in days (ADR-366): the heroes fight at the start of the day after it. 1 to 14 days, or 3 to 12 whole weeks
    /// (<see cref="TournamentRules.IsLength"/>); null is <see cref="TournamentRules.DefaultDays"/>. Only a tournament map takes one
    /// (<see cref="TournamentRules.WhyNot"/>). Kept in the record, so saves and replays play the same length.
    /// </summary>
    public int? TournamentDays { get; init; }

    /// <summary>A play-test's rules (EDIT-5, ADR-267): set by the game started from the editor's Test; null for every other game.</summary>
    public PlayTestRules? PlayTest { get; init; }
}
