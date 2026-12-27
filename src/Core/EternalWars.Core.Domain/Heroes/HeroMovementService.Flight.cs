using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Pathfinding;

namespace EternalWars.Core.Domain.Heroes;

public sealed partial class HeroMovementService
{
    // A direction key has no destination. Find the first place to land and use the same
    // interruption and movement rules as click-to-move.
    private MoveResult FlyStraight(Hero hero, Direction direction)
    {
        var route = new List<PathStep>();
        var map = RouteMap.Live(state);
        var at = hero.Position;
        var cost = 0;
        while (true)
        {
            var next = at.Step(direction);
            if (!state.Fog.IsExplored(hero.Owner, next))
            {
                return MoveResult.Interrupted;
            }

            var price = MovementRules.StepCost(state, hero, at, next, direction);
            cost += price;
            if (cost > hero.MovementPoints)
            {
                return MoveResult.NotEnoughMovementPoints;
            }

            var over = Flight.InTransit(map, hero, next);
            route.Add(new PathStep(next, over ? PathStepKind.FlyOver : PathStepKind.Walk, price, cost, 0));
            if (!over)
            {
                return Flight.SafeLanding(map, hero, next)
                    ? MoveAlong(new HeroPath(hero.Id, route)).StopReason : MoveResult.Blocked;
            }

            at = next;
        }
    }

    private readonly record struct Waypoint(MapPosition Tile, int Cost, bool CanLand);

    // One HeroMoved per uninterrupted leg. The hero never occupies a tile in transit (ADR-768).
    private MoveResult FlyAlong(Hero hero, HeroPath path, Direction heading, HashSet<HeroId>? known, int? stopAfter, int index, out int steps)
    {
        steps = 0;
        var leg = TraceFlight(hero, path, index);
        if (leg.Count == 1)
        {
            // A meeting, attack or quest bump starts from land, never from an airborne tile.
            if (path.Steps[index].Kind == PathStepKind.FlyOver)
            {
                return MoveResult.Interrupted;
            }

            var result = TryStep(hero.Id, heading);
            if (result == MoveResult.Moved)
            {
                steps++;
            }

            return result;
        }

        if (stopAfter is { } limit && limit < leg.Count - 1)
        {
            LandAtOrAfter(leg, limit);
        }

        var interrupted = known is not null && DivertOnSight(hero, leg, known);
        var last = leg[^1];
        var flight = leg.Skip(1).SkipLast(1).Select(p => p.Tile).ToArray();
        steps += leg.Count - 1;
        var landed = Enter(hero, last.Tile, last.Cost, passing: false, flight);
        return interrupted && last.Tile != path.Destination && landed == MoveResult.Moved ? MoveResult.EnemySpotted : landed;
    }

    private List<Waypoint> TraceFlight(Hero hero, HeroPath path, int first)
    {
        var map = RouteMap.Live(state);
        var leg = new List<Waypoint> { new(hero.Position, 0, true) };
        var landing = 0;
        for (var i = first; i < path.Steps.Count; i++)
        {
            var step = path.Steps[i];
            var next = step.Position;
            var at = leg[^1].Tile;
            if (step.Kind == PathStepKind.Teleport || next.Level != at.Level || !state.Fog.IsExplored(hero.Owner, next)
                || DirectionExtensions.FromOffset(next.X - at.X, next.Y - at.Y) is not { } direction)
            {
                break;
            }

            var cost = leg[^1].Cost + MovementRules.StepCost(state, hero, at, next, direction);
            var canLand = Flight.SafeLanding(map, hero, next);
            if (cost > hero.MovementPoints || (!canLand && !Flight.InTransit(map, hero, next)))
            {
                break;
            }

            leg.Add(new Waypoint(next, cost, canLand));
            if (canLand)
            {
                landing = leg.Count - 1;
            }
        }

        leg.RemoveRange(landing + 1, leg.Count - landing - 1);
        return leg;
    }

    // The affordable leg always ends on land. Manual and automatic stops never turn back.
    private static void LandAtOrAfter(List<Waypoint> leg, int index)
    {
        var landing = leg.FindIndex(index, point => point.CanLand);
        leg.RemoveRange(landing + 1, leg.Count - landing - 1);
    }

    internal int FlightLength(HeroPath path)
    {
        var hero = state.GetHero(path.Hero);
        var leg = TraceFlight(hero, path, 0);
        if (state.Options.FogMode == FogMode.ShroudWithRefog)
        {
            DivertOnSight(hero, leg, new RouteFollower(state, path).KnownEnemies!);
        }

        return leg.Count - 1;
    }

    private bool DivertOnSight(Hero hero, List<Waypoint> leg, HashSet<HeroId> known)
    {
        for (var i = 1; i < leg.Count; i++)
        {
            var at = leg[i].Tile;
            foreach (var other in state.Heroes)
            {
                if (known.Contains(other.Id) || !state.AreEnemies(hero.Owner, other.Owner)
                    || !TournamentRules.Reaches(state, hero.Owner, other.Position)
                    || !state.Fog.CanSee(at, other.Position, hero.ScoutingRadius)
                    || (AdventureMagic.VeilRank(other) >= 3 && Math.Max(Math.Abs(at.X - other.Position.X),
                        Math.Abs(at.Y - other.Position.Y)) > AdventureMagic.VeilSightRange))
                {
                    continue;
                }

                LandAtOrAfter(leg, i);
                return true;
            }
        }

        return false;
    }
}
