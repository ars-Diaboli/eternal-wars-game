using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Victory: the hero is gone, neither on the map nor in a town's garrison (ADR-112), and the player is not on its owner's team.</summary>
internal sealed class DefeatHeroHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.DefeatHero;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.defeat", ("hero", LiveHeroName(state, condition.Hero)));

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Hero is { } hero && state.Tracking.Heroes.TryGetValue(hero, out var known)
        && state.FindHero(hero) is null && state.AreEnemies(known.Owner, player.Id);

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.defeated", ("player", player.Name), ("hero", heroName ?? LiveHeroName(state, condition.Hero)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        if ((condition.Hero is { } heroId ? scenario.MapHero(heroId) : null) is not { } hero)
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-hero", ("condition", name)));
        }

        return condition.Player is { } winner && (winner == hero.Owner || scenario.AreAllies(winner, hero.Owner))
            ? new(IssueSeverity.Warning, Texts.Line("check.condition.same-team", ("condition", name)), hero.Position)
            : null;
    }
}
