using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Defeat: the hero is gone, neither on the map nor in a town's garrison (ADR-112).</summary>
internal sealed class LoseHeroHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.LoseHero;

    public override bool IsVictory => false;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.lose", ("what", LiveHeroName(state, condition.Hero)));

    public override bool LostBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Hero is { } hero && state.Tracking.Heroes.ContainsKey(hero) && state.FindHero(hero) is null;

    public override KeyedLine Lost(GameState state, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.lost", ("what", heroName ?? LiveHeroName(state, condition.Hero)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        if ((condition.Hero is { } heroId ? scenario.MapHero(heroId) : null) is null)
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-hero", ("condition", name)));
        }

        return condition.Player is null ? NeedsLoser(name) : null;
    }
}
