using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>
/// What an action handler works with: the service and its run, and the run's hero and town as they were when the action came up (null when the
/// event has none, or it has left the map).
/// </summary>
internal sealed class MapEventActionContext(MapEventService service, MapEventRun run, Hero? hero, Town? town)
{
    public Hero? CurrentHero => service.HeroOf(Run);

    public void Ask(Decisions.PendingDecision decision) => service.Ask(Run, decision);

    public Common.MapPosition? PlaceOf(IReadOnlyList<EventAction> rewards) => service.PlaceOf(Run, rewards);

    public void WriteLog(Common.PlayerId player, QuestLogEntry entry) => service.WriteLog(player, entry);

    public void Raise(Town target, Common.BuildingId building, int level) => service.Construction.Raise(target, building, level);

    public void RaiseDwelling(Town target, Creatures.CreatureDefinition line, int level) => service.Construction.RaiseDwelling(target, line, level);

    public void GiveArtifact(Hero target, Common.ArtifactId id) => service.Artifacts.Grant(target, id, Domain.Events.ArtifactSource.MapEvent);

    public void TakeArtifact(Hero target, Common.ArtifactId id) => service.Artifacts.Remove(target, id, wornFirst: true);

    public void BeginEventBattle(Hero target, IReadOnlyList<Armies.CreatureStack> army) => service.Battles.BeginEventBattle(target, army);

    public Hero Join(Common.PlayerId owner, Common.MapPosition position, HeroDefinition definition, int experience, bool movesToday) =>
        service.Recruits.Join(owner, position, definition, experience, movesToday: movesToday);

    public void GrantExperience(Hero target, int amount) => service.Progression.GrantExperience(target, amount);

    public void GainMana(Hero target, int amount) => service.Progression.GainMana(target, amount);

    public void RaiseStat(Hero target, PrimaryStat stat, int amount) => service.Progression.RaiseStat(target, stat, amount);

    public void GrantForNextBattle(Hero target, string source, int morale, int luck) =>
        service.Progression.GrantForNextBattle(target, source, morale, luck);

    public MapEventRun Run { get; } = run;

    public Hero? Hero { get; } = hero;

    public Town? Town { get; } = town;

    /// <summary>What the map object services share: the state, the publisher, the economy, the fog and the decision steps (ADR-457).</summary>
    private ObjectInteractionContext Objects => service.Objects;

    public void RemoveObject(MapObject site) => Objects.Steps.RemoveObject(site);

    public void RevealArea(Common.PlayerId viewer, Common.MapPosition center, int radius) => Objects.Fog.RevealArea(viewer, center, radius);

    public void GrantResources(Common.PlayerId player, Economy.ResourceSet amount) => Objects.Economy.Grant(player, amount);

    public void SetResources(Common.PlayerId player, Economy.ResourceSet amount) => Objects.Economy.Set(player, amount);

    public GameState State => Objects.State;

    public IEventPublisher Events => Objects.Events;

    /// <summary>The events' state (<see cref="GameState.MapEvents"/>).</summary>
    public MapEventState Data => service.Data;

    /// <summary>The expression's value for the run (it may draw from <see cref="GameState.Random"/>).</summary>
    public int Evaluate(EventExpr expr) => service.Evaluate(Run, expr);

    /// <summary>Whether the condition holds for the run.</summary>
    public bool Test(EventCondition condition) => service.Test(Run, condition);
}
