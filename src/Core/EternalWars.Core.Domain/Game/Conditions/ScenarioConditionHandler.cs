using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>
/// The defaults of a <see cref="IScenarioConditionHandler"/>: a deadline for every victory, nothing to track, never holding, the tracked hero's name, the ends of
/// surviving and of a time limit, no issue; and the names the sentences use.
/// </summary>
internal abstract class ScenarioConditionHandler : IScenarioConditionHandler
{
    public abstract ConditionKind Kind { get; }

    public abstract bool IsVictory { get; }

    public virtual bool CanHaveDeadline => IsVictory;

    public virtual bool DefeatsEveryone => false;

    public abstract KeyedLine Describe(GameState state, ScenarioCondition condition);

    public virtual ScenarioTracking Track(GameState state, ScenarioCondition condition, ScenarioTracking tracking) => tracking;

    public virtual bool WonBy(GameState state, ScenarioCondition condition, Player player) => false;

    public virtual bool LostBy(GameState state, ScenarioCondition condition, Player player) => false;

    public virtual string? HeroName(GameState state, ScenarioCondition condition) =>
        condition.Hero is { } hero && state.Tracking.Heroes.TryGetValue(hero, out var known) ? known.Name : null;

    public virtual KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) => Survived(player, condition);

    public virtual KeyedLine Lost(GameState state, ScenarioCondition condition, string? heroName) => OutOfTime(condition);

    public virtual MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name) => null;

    /// <summary>The end of a victory that is no other kind's: the player survived.</summary>
    internal static KeyedLine Survived(Player player, ScenarioCondition condition) =>
        KeyedLine.Of("end.survived", ("player", player.Name), ("day", condition.Day));

    /// <summary>The end of a defeat that is no other kind's: the time ran out.</summary>
    internal static KeyedLine OutOfTime(ScenarioCondition condition) => KeyedLine.Of("end.out-of-time", ("day", condition.Day));

    /// <summary>Whether the player, or an ally, is the owner.</summary>
    protected static bool OwnTeam(GameState state, PlayerId owner, Player player) => owner == player.Id || state.AreAllies(owner, player.Id);

    /// <summary>Whether a flag owned at the start would end the game at once: the condition's player, or any player when it names none.</summary>
    protected static bool OwnedAtStart(GameState scenario, ScenarioCondition condition, PlayerId owner) =>
        condition.Player is null ? scenario.HasPlayer(owner) : owner == condition.Player;

    /// <summary>What a sentence calls a prisoner nobody knows by name.</summary>
    protected static KeyedLine ThePrisoner => KeyedLine.Of("condition.the-prisoner");

    protected static object TownName(GameState state, MapObjectId? id) =>
        id is { } town && state.FindObject(town) is Towns.Town found ? found.Name : KeyedLine.Of("condition.a-town");

    protected static object ObjectName(GameState state, MapObjectId? id) => id is { } target && state.FindObject(target) is { } found
        ? found.Name ?? (object)KeyedLine.Of("condition.object-at", ("object", found.Definition.Name), ("x", found.Position.X), ("y", found.Position.Y))
        : KeyedLine.Of("condition.an-object");

    protected static object ArtifactName(GameState state, Common.ArtifactId? id) =>
        id is { } known && state.Artifacts.TryGet(known, out var artifact) ? artifact.Name : KeyedLine.Of("condition.an-artifact");

    /// <summary>The roster hero held in a prison, while the prison stands and its prisoner is known.</summary>
    protected static object PrisonerName(GameState state, MapObjectId? id) =>
        id is { } prison && state.FindObject(prison) is Prison { Hero: { } hero } && state.HeroRoster.Contains(hero) ? state.HeroRoster.Get(hero).Name : ThePrisoner;

    /// <summary>The hero's name while it is in the game, on the map or in a town's garrison (ADR-112).</summary>
    protected static object LiveHeroName(GameState state, HeroId? id) =>
        id is { } hero && state.FindHero(hero) is { } found ? found.Name : KeyedLine.Of("condition.a-hero");


    /// <summary>The validator's error for a defeat condition without its loser.</summary>
    protected static MapIssue NeedsLoser(string name) => new(IssueSeverity.Error, Texts.Line("check.condition.no-loser", ("condition", name)));
}
