using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Game.Conditions;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>Victory and defeat conditions (ADR-057): what they point at must exist, and a game should be able to end.</summary>
internal sealed class RulesCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Rules;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        var rules = scenario.Rules;
        if (rules.WeekEvents.Problem() is { } weekEvents)
        {
            yield return new(IssueSeverity.Error, weekEvents.Text);
        }
        else if (rules.WeekEvents.Enabled)
        {
            // Without creatures to pick, a week or month of a creature quietly becomes an ordinary week.
            if (Turns.WeekEventRules.Candidates(scenario.Creatures, rules.WeekEvents.Weekly).Count == 0)
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.rules.no-weekly-faction"));
            }

            if (Turns.WeekEventRules.Candidates(scenario.Creatures, rules.WeekEvents.Monthly).Count == 0)
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.rules.no-monthly-faction"));
            }
        }

        foreach (var condition in rules.Victory.Concat(rules.Defeat))
        {
            var name = ScenarioRules.Describe(scenario, condition).Text;
            if (condition.Player is { } player && !scenario.HasPlayer(player))
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.condition.no-player", ("condition", name)));
                continue;
            }

            if (condition.Deadline is { } deadline)
            {
                if (!condition.CanHaveDeadline)
                {
                    yield return new(IssueSeverity.Error, Texts.Line("check.condition.no-deadline", ("condition", name)));
                }
                else if (deadline < 2)
                {
                    yield return new(IssueSeverity.Error, Texts.Line("check.condition.early-deadline", ("condition", name)));
                }
            }

            if (ScenarioConditionHandlers.Find(condition.Kind)?.Problem(scenario, condition, name) is { } issue)
            {
                yield return issue;
            }
        }

        if (!rules.CanBeWon)
        {
            yield return new(IssueSeverity.Warning, Texts.Line("check.rules.cannot-be-won"));
        }
        else if (!DecidingBattles.Decides(rules) && rules.StandardVictory && rules.Victory.Count == 0
                 && scenario.Players.Where(p => scenario.HeroesOf(p.Id).Any() || scenario.ObjectsOf<Town>().Any(t => t.Owner == p.Id)).Select(p => p.Team).Distinct().Count() < 2)
        {
            yield return new(IssueSeverity.Warning, Texts.Line("check.rules.fewer-than-two-teams"));
        }

        // Team counts (ADR-117): the default teams must fit them, and with locked teams nothing at setup can fix them.
        var teams = scenario.Players.Select(p => p.Team).Distinct().Count();
        if (scenario.TeamCountProblem(teams) is { } problem)
        {
            yield return new(scenario.TeamsLocked ? IssueSeverity.Error : IssueSeverity.Warning, Texts.Line("check.rules.default-teams", ("problem", problem)));
        }

        if (scenario.MinTeams is { } fewest && fewest > scenario.Players.Count)
        {
            yield return new(IssueSeverity.Error, Texts.Plural("check.rules.min-teams", fewest, ("players", scenario.Players.Count)));
        }
    }
}
