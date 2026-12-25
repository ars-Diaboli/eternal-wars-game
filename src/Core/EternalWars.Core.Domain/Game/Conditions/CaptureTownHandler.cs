using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Victory: the player's team owns the town.</summary>
internal sealed class CaptureTownHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.CaptureTown;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.capture", ("what", TownName(state, condition.Town)));

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Town is { } id && state.FindObject(id) is Town { Owner: { } owner } && OwnTeam(state, owner, player);

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.captured", ("player", player.Name), ("what", TownName(state, condition.Town)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        if ((condition.Town is { } townId ? scenario.FindObject(townId) as Town : null) is not { } town)
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-town", ("condition", name)));
        }

        return town.Owner is { } owner && OwnedAtStart(scenario, condition, owner)
            ? new(IssueSeverity.Warning, Texts.Line("check.condition.town-owned", ("condition", name)), town.Position)
            : null;
    }
}
