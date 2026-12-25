using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>
/// Victory: the player's team freed the hero held in the prison (ADR-073) and has it, on the map or in a town's garrison (ADR-112); the game
/// remembers who sits there, as freeing the hero removes the prison.
/// </summary>
internal sealed class ReleaseHeroHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.ReleaseHero;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.release",
        ("hero", PrisonerName(state, condition.Target)));

    /// <summary>
    /// Who sits in the prison, while it stands: freeing the hero removes it, and a prisoner the map left open is drawn after the game begins
    /// (<see cref="Objects.ObjectLifecycleService.PreparePrisons"/>).
    /// </summary>
    public override ScenarioTracking Track(GameState state, ScenarioCondition condition, ScenarioTracking tracking) =>
        condition.Target is { } id && state.FindObject(id) is Prison { Hero: { } hero } && tracking.Prisoners.SetItem(id, hero) is var prisoners
        && prisoners != tracking.Prisoners
            ? tracking with { Prisoners = prisoners }
            : tracking;

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Target is { } prison && state.FindObject(prison) is null && state.Tracking.Prisoners.TryGetValue(prison, out var prisoner)
        && state.Heroes.Concat(state.GarrisonHeroes).Any(h => h.Definition == prisoner && OwnTeam(state, h.Owner, player));

    /// <summary>The freed prisoner, as the game remembered it.</summary>
    public override string? HeroName(GameState state, ScenarioCondition condition) =>
        condition.Target is { } id && state.Tracking.Prisoners.TryGetValue(id, out var hero) && state.HeroRoster.Contains(hero) ? state.HeroRoster.Get(hero).Name : null;

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.released", ("player", player.Name), ("hero", heroName ?? (object)ThePrisoner));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name) =>
        (condition.Target is { } targetId ? scenario.FindObject(targetId) : null) is not Prison
            ? new(IssueSeverity.Error, Texts.Line("check.condition.no-prison", ("condition", name))) : null;
}
