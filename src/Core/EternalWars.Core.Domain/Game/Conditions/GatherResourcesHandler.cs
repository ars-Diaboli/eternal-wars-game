using System.Globalization;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Victory: the player holds at least the amount of the resource.</summary>
internal sealed class GatherResourcesHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.GatherResources;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.gather", ("amount", Amount(condition)));

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Amount > 0 && player.Resources[condition.Resource] >= condition.Amount;

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.gathered", ("player", player.Name), ("amount", Amount(condition)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name) =>
        condition.Amount < 1 ? new(IssueSeverity.Error, Texts.Line("check.condition.no-amount")) : null;

    private static KeyedLine Amount(ScenarioCondition condition) =>
        KeyedLine.Of("info.amount-of", ("amount", condition.Amount), ("resource", KeyedLine.NameInSentence(condition.Resource)));
}
