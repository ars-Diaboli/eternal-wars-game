using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Domain.Game.Conditions;

/// <summary>Victory: a hero of the player's team, on the map or in a town's garrison (ADR-112), carries the artifact, worn or in the backpack (ADR-073).</summary>
internal sealed class ObtainArtifactHandler : ScenarioConditionHandler
{
    public override ConditionKind Kind => ConditionKind.ObtainArtifact;

    public override bool IsVictory => true;

    public override KeyedLine Describe(GameState state, ScenarioCondition condition) => KeyedLine.Of("condition.obtain",
        ("artifact", ArtifactName(state, condition.Artifact)));

    public override bool WonBy(GameState state, ScenarioCondition condition, Player player) =>
        condition.Artifact is { } artifact && state.Heroes.Concat(state.GarrisonHeroes).Any(h => h.Artifacts.Has(artifact) && OwnTeam(state, h.Owner, player));

    public override KeyedLine Achieved(GameState state, Player player, ScenarioCondition condition, string? heroName) =>
        KeyedLine.Of("end.obtained", ("player", player.Name), ("artifact", ArtifactName(state, condition.Artifact)));

    public override MapIssue? Problem(GameState scenario, ScenarioCondition condition, string name)
    {
        if (condition.Artifact is not { } artifact || !scenario.Artifacts.Contains(artifact))
        {
            return new(IssueSeverity.Error, Texts.Line("check.condition.no-artifact", ("condition", name)));
        }

        return scenario.Heroes.Any(h => h.Artifacts.Has(artifact) && OwnedAtStart(scenario, condition, h.Owner))
            ? new(IssueSeverity.Warning, Texts.Line("check.condition.artifact-carried", ("condition", name)))
            : null;
    }
}
