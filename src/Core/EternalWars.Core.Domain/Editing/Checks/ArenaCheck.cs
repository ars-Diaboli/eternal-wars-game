using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Editing.Checks;

/// <summary>
/// An arena map (ADR-097, ARN-2 e): without a combat place it is faulty (an error); warnings when two enemies can meet on day 1 (their heroes
/// reach the same ground, <see cref="DayOneReach"/>), for map events that do something only on a later day (day 2 is the battle, and there is
/// no turn after it), for victory and defeat conditions (the arena ignores them) and when fewer than two teams start with a hero or a town. A
/// combat place outside an arena can mark an optional fight on the tile immediately south of it.
/// </summary>
internal sealed class ArenaCheck : IMapCheck
{
    public IssueKind Kind => IssueKind.Rules;

    public IEnumerable<MapIssue> Check(GameState scenario)
    {
        var places = scenario.ObjectsById<CombatPlace>().ToList();
        if (!scenario.Rules.Arena)
        {
            foreach (var place in places.Where(p => !MarksDuel(scenario, p)))
            {
                yield return new(IssueSeverity.Warning, Texts.Line("check.arena.place-unused", ("place", place.Definition.Name)), place.Position);
            }

            yield break;
        }

        if (places.Count == 0)
        {
            yield return new(IssueSeverity.Error, Texts.Line("check.arena.no-place"));
        }

        foreach (var place in places)
        {
            if (place.Starts(scenario) is null)
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.arena.no-room", ("place", place.Definition.Name)), place.Position);
            }
            else if (!scenario.Map.Contains(place.AttackCell) || !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(place.AttackCell)))
            {
                yield return new(IssueSeverity.Error, Texts.Line("check.arena.attacker-ground", ("place", place.Definition.Name)), place.Position);
            }
        }

        var rules = scenario.Rules;
        if (rules.Victory.Count + rules.Defeat.Count > 0)
        {
            yield return new(IssueSeverity.Warning, Texts.Line("check.arena.conditions-ignored"));
        }

        var sides = scenario.Players.Where(p => scenario.HeroesOf(p.Id).Any() || scenario.ObjectsOf<Town>().Any(t => t.Owner == p.Id)).ToList();
        if (sides.Select(p => p.Team).Distinct().Count() < 2)
        {
            yield return new(IssueSeverity.Warning, Texts.Line("check.arena.fewer-than-two-teams"));
        }

        var reach = sides.ToDictionary(p => p.Id, p => DayOneReach(scenario, p.Id));
        for (var i = 0; i < sides.Count; i++)
        {
            for (var j = i + 1; j < sides.Count; j++)
            {
                var (a, b) = (sides[i], sides[j]);
                var common = scenario.AreEnemies(a.Id, b.Id)
                    ? reach[a.Id].Where(reach[b.Id].Contains).OrderBy(p => p.Level).ThenBy(p => p.Y).ThenBy(p => p.X).Take(1).ToList()
                    : [];
                if (common.Count > 0)
                {
                    yield return new(IssueSeverity.Warning,
                        Texts.Line("check.arena.meet-on-day-one", ("a", a.Name), ("b", b.Name)), common[0]);
                }
            }
        }

        foreach (var definition in scenario.MapEvents.Set.Events.Where(e => MapEventChecks.RunsOnlyAfter(e, ArenaRules.PreparationDay)))
        {
            yield return new(IssueSeverity.Warning,
                Texts.Line("check.arena.late-event", ("event", definition.Name)), null, definition.Name);
        }
    }

    /// <summary>The hero event offers the fight. The marker itself remains blocked and has no arena effect.</summary>
    private static bool MarksDuel(GameState scenario, CombatPlace place)
    {
        var approach = place.VisitPosition.Step(Direction.South);
        if (!place.Footprint.IsAdjacent || !scenario.MapEvents.Cells.TryGetValue(approach, out var name)
            || scenario.MapEvents.Set.Find(name) is not { Kind: MapEventKind.Hero, Enabled: true } duel
            || !scenario.Map.Contains(approach) || !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(approach))
            || scenario.ObjectCellAt(approach) is not null)
        {
            return false;
        }

        static bool Fights(EventAnswer answer) => MapEventTree.Actions(answer.Actions).Any(a => a is BattleAction { Army.Count: > 0 });

        return MapEventTree.Actions(duel.Actions).OfType<QuestionAction>()
            .Any(question => question.Answers.Any(Fights) && question.Answers.Any(answer => !Fights(answer)));
    }

    /// <summary>
    /// The ground the player's heroes can reach on an arena's day 1 (unlimited movement): from its heroes and its towns' entrances (where hired
    /// heroes appear), over passable cells that no object blocks, in 8 directions, and through gates. Monsters, garrisons, border and quest barriers
    /// are taken as passable: a hero may beat or open them that day.
    /// </summary>
    internal static MapFlood DayOneReach(GameState scenario, PlayerId player)
    {
        var reached = new MapFlood(scenario.Map);
        foreach (var start in scenario.HeroesOf(player).Select(h => h.Position)
                     .Concat(scenario.ObjectsOf<Town>().Where(t => t.Owner == player).Select(t => t.VisitPosition)))
        {
            Visit(start);
        }

        while (reached.TryNext(out var position))
        {
            if (scenario.ObjectCellAt(position) is { Cell: FootprintCell.Visit, Object: var visited } && scenario.TeleportDestination(visited) is { } exit)
            {
                Visit(exit);
            }

            foreach (var direction in DirectionExtensions.All)
            {
                MapConnectivity.Approach(scenario, reached, position.Step(direction));
            }
        }

        return reached;

        void Visit(MapPosition position)
        {
            if (MapConnectivity.OpenAfterClearing(scenario, position))
            {
                reached.Add(position);
            }
        }
    }
}
