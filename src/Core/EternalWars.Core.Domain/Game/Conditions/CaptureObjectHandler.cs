using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Victory: the player's team owns the object, one with a flag (mine, dwelling, provider, garrison, town; ADR-073).</summary>
internal sealed class CaptureObjectHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.CaptureObject;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.capture", ("what", ObjectName(state, condition.Target)));

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Target is { } id && state.FindObject(id) is IFlaggable { Owner: { } owner } && OwnTeam(state, owner, player);

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.captured", ("player", player.Name), ("what", ObjectName(state, condition.Target)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        var target = condition.Target is { } targetId ? scenario.FindObject(targetId) : null;
        if (target is not IFlaggable flagged)
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-owned-object", ("condition", name)));
        }

        return flagged.Owner is { } owner && OwnedAtStart(scenario, condition, owner)
            ? new(IssueSeverity.Warning, Texts.Line("check.condition.object-owned", ("condition", name)), target.Position)
            : null;
    }
}
