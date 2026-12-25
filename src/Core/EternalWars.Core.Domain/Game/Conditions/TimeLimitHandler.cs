using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Defeat: the calendar passed the day without the player winning; without a player it applies to every player.</summary>
internal sealed class TimeLimitHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.TimeLimit;

    public override bool IsVictory => false;

    public override bool DefeatsEveryone => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.time-limit", ("day", condition.Day));

    public override bool LostBy(GameState state, ScenarioCondition condition, Player player) => state.Date.AbsoluteDay > condition.Day;

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name) =>
        condition.Day < 1 ? new(IssueSeverity.Error, Texts.Line("check.condition.limit-day")) : null;
}
