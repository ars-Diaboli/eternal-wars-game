using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Heroes;

public sealed partial class HeroMovementService(
    GameState state, IEventPublisher events, MapObjectInteractionService interactions, MapEvents.MapEventService mapEvents, Func<long>? changes = null)
    : Turns.ITurnPhaseParticipant
{
    private readonly PathFinder _pathFinder = new(state);
    private (HeroId Hero, MapPosition Target, long Stamp, HeroPath? Path)? _lastPath;

    /// <summary>
    /// HoMM3 "last step" rule: any positive amount of movement points allows one more step,
    /// even if it costs more; the hero then has 0 left.
    /// </summary>
    public static bool CanAffordStep(int movementPointsLeft) => movementPointsLeft > 0;

    /// <summary>
    /// Plans a route through tiles the hero's owner has explored, past the objects as the owner remembers them (ADR-542). Null when
    /// unreachable. While the session's <see cref="GameSession.ChangeStamp"/> stays the same, the last route planned is given again instead of
    /// searched again (the AI checks a route before it moves along it).
    /// </summary>
    public HeroPath? FindPath(HeroId heroId, MapPosition target)
    {
        if (changes is null)
        {
            return _pathFinder.FindPath(heroId, target);
        }

        var stamp = changes();
        if (_lastPath is { } last && last.Hero == heroId && last.Target == target && last.Stamp == stamp)
        {
            return last.Path;
        }

        var path = _pathFinder.FindPath(heroId, target);
        _lastPath = (heroId, target, stamp, path);
        return path;
    }

    private PathFinder.CostMap? _hover;
    private (HeroId Hero, long Stamp) _hoverAt;

    internal int? HoverTurns(HeroId hero, MapPosition target)
    {
        var key = (hero, changes?.Invoke() ?? 0);
        if (_hover is null || changes is null || _hoverAt != key)
        {
            _hover ??= new PathFinder.CostMap();
            _hover.BeginHover(_pathFinder, state.GetHero(hero));
            _hoverAt = key;
        }

        return _hover.TurnsTo(target);
    }

    /// <summary>Plans and follows a route as far as movement points allow (click-to-move).</summary>
    internal MovementOutcome MoveTo(HeroId heroId, MapPosition target, int? stopAfter = null)
    {
        if (stopAfter <= 0)
        {
            throw new CommandRefusedException(Localisation.KeyedLine.Of("refusal.route.stop"));
        }

        var refusal = CheckCanAct(state.GetHero(heroId));
        if (refusal != MoveResult.Moved)
        {
            return new MovementOutcome(0, refusal, Arrived: false);
        }

        return FindPath(heroId, target) is { } path
            ? MoveAlong(path, stopAfter)
            : new MovementOutcome(0, MoveResult.NoPath, Arrived: false);
    }

    /// <summary>
    /// Follows a planned path step by step, publishing one <see cref="HeroMoved"/> per step. Stops at the
    /// first step that cannot be made (usually <see cref="MoveResult.NotEnoughMovementPoints"/> at a day
    /// boundary), when a visit or meeting opens a decision, when a battle starts, or where the
    /// <see cref="RouteFollower"/> ends the walk. Every step is re-validated, so stale paths are safe.
    /// </summary>
    internal MovementOutcome MoveAlong(HeroPath path, int? stopAfter = null)
    {
        var hero = state.GetHero(path.Hero);
        var steps = 0;
        var route = new RouteFollower(state, path);
        while (route.Next() is { } step)
        {
            var distance = 1;
            var result = hero.IsFlying
                ? FlyAlong(hero, path, step.Direction, route.KnownEnemies, stopAfter - steps, route.Index, out distance)
                : TryStep(path.Hero, step.Direction, step.Passing);
            route.Took(result, distance);
            steps += distance;
            if (steps >= stopAfter && route.Outcome is null)
            {
                return new MovementOutcome(steps, MoveResult.Moved, hero.Position == path.Destination);
            }
        }

        return route.Outcome!;
    }

    /// <summary>
    /// One step. Stepping towards another hero is an encounter instead of a move: own hero → exchange
    /// (<see cref="MoveResult.Met"/>), enemy → battle (<see cref="MoveResult.BattleStarted"/>, an ambush if
    /// the enemy was unseen), ally → <see cref="MoveResult.Occupied"/>. <paramref name="passing"/>: the hero means to walk on past the tile.
    /// </summary>
    internal MoveResult TryStep(HeroId heroId, Direction direction, bool passing = false)
    {
        var hero = state.GetHero(heroId);
        var refusal = CheckCanAct(hero);
        if (refusal != MoveResult.Moved)
        {
            return refusal;
        }

        var target = hero.Position.Step(direction);
        if (hero.IsFlying && Flight.Over(RouteMap.Live(state), hero, target))
        {
            return FlyStraight(hero, direction);
        }

        // An A cell is a legal interaction target, never a place to stand.
        var tile = state.ObjectCellAt(target) is { Cell: FootprintCell.Adjacent }
            ? MovementRules.CheckGround(state, target) : MovementRules.CheckTile(state, target);
        if (tile != MoveResult.Moved)
        {
            return tile;
        }

        var cost = MovementRules.StepCost(state, hero, hero.Position, target, direction);
        if (!CanAffordStep(hero.MovementPoints) || (hero.IsFlying && cost > hero.MovementPoints))
        {
            return MoveResult.NotEnoughMovementPoints;
        }

        return Approach(hero, target, cost, passing);
    }

    private MoveResult Approach(Hero hero, MapPosition target, int cost, bool passing)
    {
        if (state.HeroAt(target) is { } other)
        {
            switch (MovementRules.Classify(state, hero.Owner, other))
            {
                case HeroEncounter.Own:
                    interactions.Meet(hero, other);
                    return MoveResult.Met;
                case HeroEncounter.Enemy when Sanctuary.ShelterAt(state, target) is { } shelter:
                    events.Publish(new MapObjectRefused(hero.Id, shelter.Id,
                        KeyedLine.Of("refusal.sanctuary", ("hero", other.Name))));
                    return MoveResult.Occupied;
                case HeroEncounter.Enemy when hero.Army.IsEmpty:
                    return MoveResult.NoArmy;
                case HeroEncounter.Enemy:
                    interactions.StartBattle(hero, other, isAmbush: !state.CanSee(hero.Owner, other));
                    return MoveResult.BattleStarted;
                default:
                    return MoveResult.Occupied;
            }
        }

        // Border guards and gates let only key holders onto their tile (ADR-071).
        if (BorderRules.Barring(state, hero.Owner, target) is { } post)
        {
            events.Publish(new MapObjectRefused(hero.Id, post.Id, KeyedLine.Of("refusal.key-holder", ("colour", KeyedLine.NameInSentence(post.Colour)))));
            return MoveResult.Blocked;
        }

        var cell = state.ObjectCellAt(target);
        // A blocked walk-on gate shows its quest without charging entry. An adjacent guard
        // is an ordinary paid interaction, including when a stack protects it.
        if (cell is not { Cell: FootprintCell.Adjacent } && QuestRules.Barring(state, hero, target) is { } quest)
        {
            interactions.Visit(hero, quest);
            return MoveResult.QuestVisited;
        }

        var entrance = cell is { Cell: FootprintCell.Visit or FootprintCell.Adjacent } point ? point.Object : null;

        // Monsters are attacked from where the hero stands; guards intercept anyone entering their area (ADR-040).
        if (entrance is MonsterGuard monster)
        {
            if (hero.Army.IsEmpty)
            {
                return MoveResult.NoArmy;
            }

            interactions.Visit(hero, monster);
            return MoveResult.GuardEncountered;
        }

        // Only loose pickups can be taken from under a classic guard (ADR-065).
        var (firstGuard, area) = FirstGuard(target);
        var adjacent = cell is { Cell: FootprintCell.Adjacent }
            || (!state.AdjacentPickups && firstGuard is not null && entrance?.IsPickup == true);
        var guard = adjacent && entrance?.IsPickup == true ? area : firstGuard;
        if (guard is not null)
        {
            if (hero.Army.IsEmpty)
            {
                return MoveResult.NoArmy;
            }

            interactions.Visit(hero, guard);
            return MoveResult.GuardEncountered;
        }

        if (hero.Army.IsEmpty && entrance?.IsDefendedAgainst(state, hero.Owner) == true)
        {
            return MoveResult.NoArmy;
        }

        return adjacent && entrance is not null ? VisitFromBeside(hero, entrance, cost) : Enter(hero, target, cost, passing);
    }

    // Pay for the approach without moving, revealing terrain or triggering arrival effects (ADR-801).
    private MoveResult VisitFromBeside(Hero hero, MapObject entrance, int cost)
    {
        if (entrance is Sanctuary && state.Heroes.Any(other => other != hero && other.AdjacentVisit == entrance.Id))
        {
            return MoveResult.Occupied;
        }

        var before = hero.MovementPoints;
        hero.MovementPoints = Math.Max(0, before - cost);
        MapObjectVisitors.Approach(state, hero, entrance);
        if (hero.MovementPoints != before)
        {
            events.Publish(new HeroMovementGained(hero.Id, hero.MovementPoints - before, hero.MovementPoints));
        }

        var origin = hero.Position;
        interactions.Visit(hero, entrance);
        return entrance is QuestSite { IsBarrier: true } ? MoveResult.QuestVisited
            : state.Battle is not null ? MoveResult.BattleStarted
            : state.PendingDecision is not null ? MoveResult.DecisionPending
            : hero.Position != origin ? MoveResult.Moved
            : MoveResult.CollectedFromAdjacent;
    }

    private MoveResult Enter(Hero hero, MapPosition target, int cost, bool passing, IReadOnlyList<MapPosition>? flight = null)
    {
        var from = hero.Position;
        hero.Position = target;
        hero.MovementPoints = Math.Max(0, hero.MovementPoints - cost);
        events.Publish(new HeroMoved(hero.Id, from, target, hero.MovementPoints, passing, flight));

        // Flight only meets guards at touchdown. Resolve from the actual landing, including a forced one.
        if (flight is not null && FirstGuard(target).First is { } guard)
        {
            interactions.Visit(hero, guard);
            return MoveResult.GuardEncountered;
        }

        if (state.ObjectCellAt(target) is { Cell: FootprintCell.Visit } visit)
        {
            // Only a deliberate stop on a deposit asks the player to buy it (ADR-599).
            if (!passing || visit.Object is not Deposit)
            {
                interactions.Visit(hero, visit.Object);
            }
        }
        else
        {
            // An invisible event cell (ADR-115, EVT-2 a): its hero event runs on every step; a message, question or battle ends the route.
            mapEvents.OnHeroEntered(hero, target);
        }

        return MoveResult.Moved;
    }

    void Turns.ITurnPhaseParticipant.PrepareTurn(PlayerId player) => RestoreMovement(player);

    internal void RestoreMovement(PlayerId owner)
    {
        foreach (var hero in state.HeroesOf(owner))
        {
            hero.MaxMovementPoints = MovementAllowance.Daily(state, hero);
            hero.MovementPoints = hero.MaxMovementPoints;
            events.Publish(new HeroMovementRestored(hero.Id, hero.MovementPoints));
        }

        // A garrison hero rests too (ADR-112); its allowance is worked out again from the army it leads out (TownService.LeaveGarrison). On an
        // arena map's preparation day it may come out and still go anywhere (ADR-097).
        foreach (var hero in state.GarrisonHeroes.Where(h => h.Owner == owner))
        {
            if (Game.ArenaRules.IsPreparationDay(state))
            {
                hero.MaxMovementPoints = Game.ArenaRules.PreparationMovement;
            }

            hero.MovementPoints = hero.MaxMovementPoints;
        }
    }

    // Only the lowest id and the first area guard matter. Neither needs a sorted list.
    private (MonsterGuard? First, MonsterGuard? Area) FirstGuard(MapPosition target)
    {
        MonsterGuard? first = null;
        MonsterGuard? area = null;
        if (state.IsGuarded(target))
        {
            foreach (var direction in DirectionExtensions.All)
            {
                if (state.ObjectCellAt(target.Step(direction))?.Object is not MonsterGuard guard)
                {
                    continue;
                }

                if (first is null || guard.Id.Value < first.Id.Value)
                {
                    first = guard;
                }

                if (guard.Mode == GuardMode.Area && (area is null || guard.Id.Value < area.Id.Value))
                {
                    area = guard;
                }
            }
        }

        return (first, area);
    }

    private MoveResult CheckCanAct(Hero hero)
    {
        if (!state.IsStarted || !state.IsTurnOf(hero.Owner))
        {
            return MoveResult.NotYourTurn;
        }

        return state.PendingDecision is null ? MoveResult.Moved : MoveResult.DecisionPending;
    }
}
