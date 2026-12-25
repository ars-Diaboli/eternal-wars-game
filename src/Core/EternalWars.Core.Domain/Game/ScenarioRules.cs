using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game.Conditions;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game;

/// <summary>What a <see cref="ScenarioCondition"/> asks for (ADR-057).</summary>
public enum ConditionKind
{
    /// <summary>Victory: the player's team owns <see cref="ScenarioCondition.Town"/>.</summary>
    CaptureTown,

    /// <summary>Victory: <see cref="ScenarioCondition.Hero"/> is gone, and the player is not on its owner's team.</summary>
    DefeatHero,

    /// <summary>Victory: the player holds at least <see cref="ScenarioCondition.Amount"/> of <see cref="ScenarioCondition.Resource"/>.</summary>
    GatherResources,

    /// <summary>Victory: the calendar reached absolute day <see cref="ScenarioCondition.Day"/> with the player still in the game.</summary>
    SurviveUntilDay,

    /// <summary>Defeat: the player no longer owns <see cref="ScenarioCondition.Town"/>.</summary>
    LoseTown,

    /// <summary>Defeat: <see cref="ScenarioCondition.Hero"/> is gone.</summary>
    LoseHero,

    /// <summary>Defeat: the calendar passed absolute day <see cref="ScenarioCondition.Day"/> without the player winning.</summary>
    TimeLimit,

    /// <summary>Victory: the player's team owns <see cref="ScenarioCondition.Target"/>, an object with a flag (mine, dwelling, provider, garrison, town; ADR-073).</summary>
    CaptureObject,

    /// <summary>Victory: a hero of the player's team carries <see cref="ScenarioCondition.Artifact"/>, worn or in the backpack (ADR-073).</summary>
    ObtainArtifact,

    /// <summary>Victory: the player's team freed the hero held in the prison <see cref="ScenarioCondition.Target"/> (ADR-073).</summary>
    ReleaseHero,

    /// <summary>Defeat: no hero of the player carries <see cref="ScenarioCondition.Artifact"/> any more (ADR-073).</summary>
    LoseArtifact,
}

/// <summary>
/// One victory or defeat condition of a scenario (ADR-057). Which fields matter depends on <see cref="Kind"/>.
/// <see cref="Player"/> restricts the condition to one player; without it the condition applies to every player
/// (defeat conditions that name a town or hero then apply to its starting owner: the editor fills it in).
/// <see cref="Deadline"/> (ADR-073): a victory condition not met by that absolute day defeats the players it applies to.
/// </summary>
public sealed record ScenarioCondition(
    ConditionKind Kind,
    PlayerId? Player = null,
    MapObjectId? Town = null,
    HeroId? Hero = null,
    ResourceType Resource = ResourceType.Gold,
    int Amount = 0,
    int Day = 0,
    MapObjectId? Target = null,
    Common.ArtifactId? Artifact = null,
    int? Deadline = null)
{
    /// <summary>Whether it is a victory condition (its kind's handler, <see cref="ScenarioConditionHandlers"/>).</summary>
    public bool IsVictory => ScenarioConditionHandlers.Find(Kind)?.IsVictory ?? false;

    /// <summary>Whether a deadline makes sense: every victory condition but surviving, which has its own day.</summary>
    public bool CanHaveDeadline => ScenarioConditionHandlers.Find(Kind)?.CanHaveDeadline ?? false;

    public static ScenarioCondition CaptureTown(MapObjectId town, PlayerId? player = null) => new(ConditionKind.CaptureTown, player, Town: town);

    public static ScenarioCondition DefeatHero(HeroId hero, PlayerId? player = null) => new(ConditionKind.DefeatHero, player, Hero: hero);

    public static ScenarioCondition GatherResources(ResourceType resource, int amount, PlayerId? player = null) =>
        new(ConditionKind.GatherResources, player, Resource: resource, Amount: amount);

    public static ScenarioCondition SurviveUntilDay(int day, PlayerId? player = null) => new(ConditionKind.SurviveUntilDay, player, Day: day);

    public static ScenarioCondition LoseTown(MapObjectId town, PlayerId player) => new(ConditionKind.LoseTown, player, Town: town);

    public static ScenarioCondition LoseHero(HeroId hero, PlayerId player) => new(ConditionKind.LoseHero, player, Hero: hero);

    public static ScenarioCondition TimeLimit(int day, PlayerId? player = null) => new(ConditionKind.TimeLimit, player, Day: day);

    public static ScenarioCondition CaptureObject(MapObjectId target, PlayerId? player = null) => new(ConditionKind.CaptureObject, player, Target: target);

    public static ScenarioCondition ObtainArtifact(Common.ArtifactId artifact, PlayerId? player = null) => new(ConditionKind.ObtainArtifact, player, Artifact: artifact);

    public static ScenarioCondition ReleaseHero(MapObjectId prison, PlayerId? player = null) => new(ConditionKind.ReleaseHero, player, Target: prison);

    public static ScenarioCondition LoseArtifact(Common.ArtifactId artifact, PlayerId player) => new(ConditionKind.LoseArtifact, player, Artifact: artifact);

    /// <summary>The same condition, to be met by absolute day <paramref name="day"/>.</summary>
    public ScenarioCondition By(int day) => this with { Deadline = day };
}

/// <summary>
/// How a scenario is won and lost (ADR-057), set by the map author in the editor and stored in the map. A game ends
/// when one team wins; the first victory condition that holds decides, in turn order.
/// </summary>
/// <param name="Victory">Special victory conditions: any one of them wins the game for the player's team.</param>
/// <param name="Defeat">Special defeat conditions: any one of them eliminates the player.</param>
/// <param name="StandardVictory">The last team standing wins (the default victory: defeat every enemy).</param>
/// <param name="Elimination">A player with no towns and no heroes is eliminated (the default defeat).</param>
/// <param name="GraceDays">
/// HoMM3's rule: a player that owned a town and has none any more is eliminated after this many days unless it owns a
/// town again; 0 turns the countdown off. Needs <see cref="Elimination"/>.
/// </param>
/// <param name="MaxHeroes">
/// How many heroes a player may have on the map at once, 1 to <see cref="HeroLimit"/> (ADR-068); hiring and prisons respect it.
/// </param>
public sealed record ScenarioRules(
    IReadOnlyList<ScenarioCondition> Victory,
    IReadOnlyList<ScenarioCondition> Defeat,
    bool StandardVictory = true,
    bool Elimination = true,
    int GraceDays = ScenarioRules.DefaultGraceDays,
    int MaxHeroes = ScenarioRules.HeroLimit)
{
    public const int DefaultGraceDays = 7;

    /// <summary>The most heroes a map may allow a player (and the default).</summary>
    public const int HeroLimit = 8;

    /// <summary>The default: defeat every enemy, no towns and no heroes means defeat.</summary>
    public static ScenarioRules Default { get; } = new([], []);

    /// <summary>A sandbox: nobody wins or is eliminated, the game never ends (tests, experiments).</summary>
    public static ScenarioRules Endless { get; } = new([], [], StandardVictory: false, Elimination: false);

    /// <summary>The week and month events (ADR-073, ADR-075): on by default, from the second week, creatures of the playable towns.</summary>
    public Turns.WeekEventSettings WeekEvents { get; init; } = Turns.WeekEventSettings.Default;

    /// <summary>
    /// The map's difficulty (ADR-101, ADR-225): the level the new-game screen preselects, and what a game created without one counts as in the
    /// ranking. Null counts as Normal. It changes no rule (the AI plays the same at every difficulty).
    /// </summary>
    public Difficulty? Difficulty { get; init; }

    /// <summary>The heroes, artifacts, spells and skills the map bans (ADR-126); none by default.</summary>
    public MapBans Bans { get; init; } = MapBans.None;

    /// <summary>
    /// An arena map (ADR-097, ADR-100; <see cref="ArenaRules"/>): a day of preparation, then one battle decides the game. The victory and defeat
    /// conditions, the last team standing and the elimination do not count; nobody is defeated before the battle. Off by default.
    /// </summary>
    public bool Arena { get; init; }

    /// <summary>
    /// A tournament map (ADR-366; <see cref="TournamentRules"/>): two players build up apart, each in a cut-off zone, for the length chosen when the
    /// game is created (<see cref="GameOptions.TournamentDays"/>); then their heroes fight one battle that decides the game. Exactly two players, no
    /// teams, one hero each, never an arena too (<see cref="TournamentRules.WhyNot"/>). Off by default.
    /// </summary>
    public bool Tournament { get; init; }

    /// <summary>The map's rumours (ADR-257): the taverns tell one a week, in turn (<see cref="Towns.TavernRules.Rumour"/>); none by default.</summary>
    public IReadOnlyList<string> Rumours { get; init; } = [];

    /// <summary>The longest a rumour may be, in characters.</summary>
    public const int RumourLength = 500;

    /// <summary>The most rumours a map may have.</summary>
    public const int MaxRumours = 100;

    /// <summary>Whether a text may be a rumour: not blank, at most <see cref="RumourLength"/> characters, on one line.</summary>
    public static bool IsFitRumour(string rumour) =>
        !string.IsNullOrWhiteSpace(rumour) && rumour.Length <= RumourLength && rumour.IndexOfAny(['\n', '\r']) < 0;

    public bool IsDefault => Victory.Count == 0 && Defeat.Count == 0 && StandardVictory && Elimination && GraceDays == DefaultGraceDays
        && MaxHeroes == HeroLimit && WeekEvents.IsDefault && Difficulty is null && Bans.IsEmpty && !Arena && !Tournament && Rumours.Count == 0;

    /// <summary>Whether a scenario with these rules can be won at all.</summary>
    public bool CanBeWon => Arena || Tournament || StandardVictory || Victory.Count > 0;

    /// <summary>A short sentence for a condition, for the editor and the game's result screen.</summary>
    public static KeyedLine Describe(GameState state, ScenarioCondition condition)
    {
        var what = ScenarioConditionHandlers.Find(condition.Kind)?.Describe(state, condition) ?? KeyedLine.Written(condition.Kind.ToString());
        if (condition.Deadline is { } deadline)
        {
            what = KeyedLine.Of("condition.by-day", ("what", what), ("day", deadline));
        }

        return condition.Player is { } player && state.HasPlayer(player)
            ? KeyedLine.Of("condition.for-player", ("player", state.GetPlayer(player).Name), ("what", what))
            : what;
    }

    /// <summary>What a player achieved with a victory condition: the reason a game ended.</summary>
    internal static KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        ScenarioConditionHandlers.Find(condition.Kind)?.Achieved(state, player, condition, heroName) ?? ScenarioConditionHandler.Survived(player, condition);

    /// <summary>Why a defeat condition eliminated its player.</summary>
    internal static KeyedLine Lost(GameState state, ScenarioCondition condition, string? heroName) =>
        ScenarioConditionHandlers.Find(condition.Kind)?.Lost(state, condition, heroName) ?? ScenarioConditionHandler.OutOfTime(condition);

    /// <summary>Why a missed deadline eliminated a player (ADR-073).</summary>
    internal static KeyedLine Missed(GameState state, ScenarioCondition condition) =>
        KeyedLine.Of("end.missed-deadline", ("what", Describe(state, condition with { Player = null })));
}

/// <summary>How a game ended (<see cref="GameState.Outcome"/>).</summary>
/// <param name="Winners">The surviving players of the winning team; empty when nobody won.</param>
/// <param name="Reason">What decided it.</param>
/// <param name="Date">The day it ended.</param>
public sealed record GameOutcome(IReadOnlyList<PlayerId> Winners, KeyedLine Reason, GameDate Date)
{
    public bool HasWinner => Winners.Count > 0;

    public bool Won(PlayerId player) => Winners.Contains(player);
}
