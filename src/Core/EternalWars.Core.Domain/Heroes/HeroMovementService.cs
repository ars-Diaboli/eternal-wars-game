using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Heroes;

public sealed class HeroMovementService(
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
    internal MovementOutcome MoveTo(HeroId heroId, MapPosition target)
    {
        var refusal = CheckCanAct(state.GetHero(heroId));
        if (refusal != MoveResult.Moved)
        {
            return new MovementOutcome(0, refusal, Arrived: false);
        }

        return FindPath(heroId, target) is { } path
            ? MoveAlong(path)
            : new MovementOutcome(0, MoveResult.NoPath, Arrived: false);
    }

    /// <summary>
    /// Follows a planned path step by step, publishing one <see cref="HeroMoved"/> per step. Stops at the
    /// first step that cannot be made (usually <see cref="MoveResult.NotEnoughMovementPoints"/> at a day
    /// boundary), when a visit or meeting opens a decision, when a battle starts, or, in refog mode, when
    /// an enemy hero comes into sight. Every step is re-validated, so stale paths are safe.
    /// </summary>
    /// <remarks>
    /// The route was planned over what the owner remembers (ADR-542); each step meets the map as it is (<see cref="TryStep"/>): a cell blocked in
    /// truth stops the hero before it, a tile guarded in truth starts the encounter, an entrance there in truth is visited, and the walk stops after
    /// visiting one the route walked over (ADR-013). When what the owner remembers changes on the way (an object came into sight, or was seen
    /// gone), the walk stops where the rest is no longer a route (<see cref="RouteRules.Holds"/>), as for an enemy hero spotted.
    /// </remarks>
    internal MovementOutcome MoveAlong(HeroPath path)
    {
        var hero = state.GetHero(path.Hero);
        var watchForEnemies = state.Options.FogMode == FogMode.ShroudWithRefog;
        var knownEnemies = watchForEnemies ? VisibleEnemies(hero.Owner) : null;
        var memory = state.Memory.Recall(hero.Owner);
        var remembered = memory.Changes;
        var steps = 0;
        for (var index = 0; index < path.Steps.Count; index++)
        {
            var step = path.Steps[index];
            if (step.Kind == PathStepKind.Teleport)
            {
                // The gate visit on the previous step already moved the hero.
                if (hero.Position != step.Position)
                {
                    return Outcome(MoveResult.Interrupted);
                }

                continue;
            }

            var direction = step.Position.Level == hero.Position.Level
                ? DirectionExtensions.FromOffset(step.Position.X - hero.Position.X, step.Position.Y - hero.Position.Y)
                : null;
            if (direction is null)
            {
                return Outcome(MoveResult.Interrupted);
            }

            // An entrance the route walked over that ends a route in truth (a garrison that changed flags unseen) is visited, and the walk stops.
            var visitEnds = index < path.Steps.Count - 1
                && RouteRules.After(RouteMap.Live(state), hero, step.Position, teleported: false).Onward == Onward.Visit;
            var result = TryStep(hero.Id, direction.Value, passing: index < path.Steps.Count - 1);
            if (result != MoveResult.Moved)
            {
                return Outcome(result);
            }

            steps++;
            if (state.PendingDecision is not null)
            {
                return Outcome(MoveResult.DecisionPending);
            }

            if (visitEnds)
            {
                return Outcome(MoveResult.Interrupted);
            }

            if (knownEnemies is not null && SpottedEnemy(hero.Owner, knownEnemies))
            {
                return Outcome(MoveResult.EnemySpotted);
            }

            if (memory.Changes != remembered)
            {
                remembered = memory.Changes;
                if (!RestHolds(path, index))
                {
                    return Outcome(MoveResult.Interrupted);
                }
            }
        }

        return Outcome(MoveResult.Moved);

        MovementOutcome Outcome(MoveResult reason) => new(steps, reason, hero.Position == path.Destination);

        // The rest of the route from where the hero stands (past the gate's jump of this step's visit), on the map its owner remembers now.
        bool RestHolds(HeroPath route, int done)
        {
            var next = done + 1;
            if (next < route.Steps.Count && route.Steps[next].Kind == PathStepKind.Teleport && hero.Position == route.Steps[next].Position)
            {
                next++;
            }

            return RouteRules.Holds(RouteMap.Of(state, hero.Owner, RouteView.Owner), hero, route, next);
        }
    }

    /// <summary>
    /// One step. Stepping towards another hero is an encounter instead of a move: own hero → exchange
    /// (<see cref="MoveResult.Met"/>), enemy → battle (<see cref="MoveResult.BattleStarted"/>, an ambush if
    /// the enemy was unseen), ally → <see cref="MoveResult.Occupied"/>.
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
        var tile = MovementRules.CheckTile(state, target);
        if (tile != MoveResult.Moved)
        {
            return tile;
        }

        if (!CanAffordStep(hero.MovementPoints))
        {
            return MoveResult.NotEnoughMovementPoints;
        }

        if (state.HeroAt(target) is { } other)
        {
            switch (MovementRules.Classify(state, hero.Owner, other))
            {
                case HeroEncounter.Own:
                    interactions.Meet(hero, other);
                    return MoveResult.Met;
                case HeroEncounter.Enemy when Sanctuary.Protects(state, target):
                    events.Publish(new MapObjectRefused(hero.Id, state.ObjectCellAt(target)!.Value.Object.Id,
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

        // A Quest Guard stops everyone, a Quest Gate those who do not meet its quest: the bump shows or offers the quest (EVT-5).
        if (QuestRules.Barring(state, hero, target) is { } quest)
        {
            interactions.Visit(hero, quest);
            return MoveResult.QuestVisited;
        }

        var cost = MovementRules.StepCost(state, hero, hero.Position, target, direction);
        var entrance = state.ObjectCellAt(target) is { Cell: FootprintCell.Visit } cell ? cell.Object : null;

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

        if (FirstGuard(target) is ({ } firstGuard, var area))
        {
            var isPickup = entrance?.IsPickup == true;
            if (isPickup && entrance is not null && area is null)
            {
                // HoMM3: a pickup next to Classic monsters can be grabbed from outside their zone without a fight; the grab costs the step.
                var before = hero.MovementPoints;
                hero.MovementPoints = Math.Max(0, before - cost);
                if (hero.MovementPoints != before)
                {
                    events.Publish(new HeroMovementGained(hero.Id, hero.MovementPoints - before, hero.MovementPoints));
                }

                interactions.Visit(hero, entrance);
                return MoveResult.CollectedFromAdjacent;
            }

            // A pickup is defended by the Area stacks guarding it (ADR-065); anything else by the first guard.
            var guard = isPickup ? area! : firstGuard;

            if (hero.Army.IsEmpty)
            {
                return MoveResult.NoArmy;
            }

            interactions.Visit(hero, guard);
            return MoveResult.GuardEncountered;
        }

        if (entrance?.IsDefendedAgainst(state, hero.Owner) == true && hero.Army.IsEmpty)
        {
            return MoveResult.NoArmy;
        }

        var from = hero.Position;
        hero.Position = target;
        hero.MovementPoints = Math.Max(0, hero.MovementPoints - cost);
        events.Publish(new HeroMoved(hero.Id, from, target, hero.MovementPoints));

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

    private bool SpottedEnemy(PlayerId viewer, HashSet<HeroId> known)
    {
        foreach (var hero in state.Heroes)
        {
            if (!known.Contains(hero.Id) && state.AreEnemies(viewer, hero.Owner) && state.CanSee(viewer, hero))
            {
                return true;
            }
        }

        return false;
    }

    private HashSet<HeroId> VisibleEnemies(PlayerId viewer) =>
        state.Heroes.Where(h => state.AreEnemies(viewer, h.Owner) && state.CanSee(viewer, h)).Select(h => h.Id).ToHashSet();

    private MoveResult CheckCanAct(Hero hero)
    {
        if (!state.IsStarted || !state.IsTurnOf(hero.Owner))
        {
            return MoveResult.NotYourTurn;
        }

        return state.PendingDecision is null ? MoveResult.Moved : MoveResult.DecisionPending;
    }
}
