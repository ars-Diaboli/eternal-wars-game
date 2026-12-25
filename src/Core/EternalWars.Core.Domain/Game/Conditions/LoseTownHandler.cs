using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Defeat: the player no longer owns the town.</summary>
internal sealed class LoseTownHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.LoseTown;

    public override bool IsVictory => false;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.lose", ("what", TownName(state, condition.Town)));

    public override bool LostBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Town is { } id && state.FindObject(id) is Town town && town.Owner != player.Id;

    public override KeyedLine Lost(GameState state, ScenarioCondition condition, string? heroName) => KeyedLine.Of("end.lost",
        ("what", TownName(state, condition.Town)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        if ((condition.Town is { } townId ? scenario.FindObject(townId) as Town : null) is not { } town)
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-town", ("condition", name)));
        }

        if (condition.Player is null)
        {
            return NeedsLoser(name);
        }

        return town.Owner != condition.Player
            ? new(IssueSeverity.Warning, Texts.Line("check.condition.town-not-owned", ("condition", name)), town.Position)
            : null;
    }
}
