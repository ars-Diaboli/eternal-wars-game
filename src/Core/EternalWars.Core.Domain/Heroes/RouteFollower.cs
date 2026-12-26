using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>The next step of a route: where to, and whether the route goes on past that tile.</summary>
internal readonly record struct RouteStep(Direction Direction, bool Passing);

/// <summary>
/// A hero on its way along a planned route: which step comes next and whether the walk goes on after it. The rules' whole move
/// (<see cref="HeroMovementService.MoveAlong"/>) and the walk a screen orders one step at a time (<see cref="Presentation.HeroWalks"/>, ADR-761)
/// both follow it, so they stop at the same places. The caller asks for the <see cref="Next"/> step, has it made, and tells how it went
/// (<see cref="Took"/>), until there is an <see cref="Outcome"/>.
/// </summary>
/// <remarks>
/// The route was planned over what the owner remembers (ADR-542); each step meets the map as it is (<see cref="HeroMovementService.TryStep"/>):
/// a cell blocked in truth stops the hero before it, a tile guarded in truth starts the encounter, an entrance there in truth is visited, and the
/// walk stops after visiting one the route walked over (ADR-013). When what the owner remembers changes on the way (an object came into sight, or
/// was seen gone), the walk stops where the rest is no longer a route (<see cref="RouteRules.Holds"/>); in refog mode it stops when an enemy hero
/// comes into sight.
/// </remarks>
internal sealed class RouteFollower
{
    private readonly GameState _state;
    private readonly HeroPath _path;
    private readonly PlayerId _owner;
    private readonly HashSet<HeroId>? _knownEnemies;
    private readonly ObjectMemory.Recollection _memory;
    private long _remembered;

    /// <summary>The step to make next.</summary>
    private int _next;

    private int _taken;
    internal int Index => _next;
    internal HashSet<HeroId>? KnownEnemies => _knownEnemies;

    /// <summary>Where the route has brought the hero: anything else that moves it (a spell) ends the walk.</summary>
    private MapPosition _at;

    /// <summary>The step being made enters an entrance the route walks over that ends a route in truth (a garrison that changed flags unseen).</summary>
    private bool _visitEnds;

    public RouteFollower(GameState state, HeroPath path)
    {
        _state = state;
        _path = path;
        var hero = state.GetHero(path.Hero);
        (_owner, _at) = (hero.Owner, hero.Position);
        _knownEnemies = state.Options.FogMode == FogMode.ShroudWithRefog ? VisibleEnemies() : null;
        _memory = state.Memory.Recall(_owner);
        _remembered = _memory.Changes;
    }

    /// <summary>How far the hero got and why it stopped; null while the walk goes on.</summary>
    public MovementOutcome? Outcome { get; private set; }

    /// <summary>Whether the hero stands elsewhere than the last step it was told of left it (<see cref="Took"/>).</summary>
    public bool HasMoved => _state.FindHero(_path.Hero) is { } hero && hero.Position != _at;

    /// <summary>The step to make now; null once the walk is over (<see cref="Outcome"/>).</summary>
    public RouteStep? Next()
    {
        if (Outcome is not null)
        {
            return null;
        }

        if (_state.FindHero(_path.Hero) is not { } hero || hero.Position != _at)
        {
            return End(MoveResult.Interrupted);
        }

        SkipJumps(hero);
        if (_next == _path.Steps.Count)
        {
            return End(MoveResult.Moved);
        }

        // What the owner remembers may have changed by this walk's last step or, between two steps, by anyone's.
        if (_memory.Changes != _remembered)
        {
            _remembered = _memory.Changes;
            if (!RouteRules.Holds(RouteMap.Of(_state, _owner, RouteView.Owner), hero, _path, _next))
            {
                return End(MoveResult.Interrupted);
            }
        }

        // A gate that did not take the hero to the route's exit leaves it a jump away: no direction leads there.
        var step = _path.Steps[_next];
        if (step.Kind == PathStepKind.Teleport || step.Position.Level != hero.Position.Level
            || DirectionExtensions.FromOffset(step.Position.X - hero.Position.X, step.Position.Y - hero.Position.Y) is not { } direction)
        {
            return End(MoveResult.Interrupted);
        }

        var passing = _next < _path.Steps.Count - 1;
        _visitEnds = !hero.IsFlying && passing && RouteRules.After(RouteMap.Live(_state), hero, step.Position, teleported: false).Onward == Onward.Visit;
        return new RouteStep(direction, passing);
    }

    /// <summary>The step given by <see cref="Next"/> was tried, with this <paramref name="result"/>.</summary>
    public void Took(MoveResult result, int distance = 1)
    {
        if (result != MoveResult.Moved)
        {
            End(result);
            return;
        }

        _taken += distance;
        _next += distance;
        var hero = _state.FindHero(_path.Hero);
        if (hero is not null)
        {
            _at = hero.Position;
            SkipJumps(hero);
        }

        if (_state.PendingDecision is not null)
        {
            End(MoveResult.DecisionPending);
        }
        else if (_visitEnds)
        {
            End(MoveResult.Interrupted);
        }
        else if (_knownEnemies is not null && !(hero is { IsFlying: true } && _next == _path.Steps.Count) && SpottedEnemy(_knownEnemies))
        {
            End(MoveResult.EnemySpotted);
        }
        else if (_next == _path.Steps.Count)
        {
            End(MoveResult.Moved);
        }
    }

    /// <summary>The gate visited by the last step has already moved the hero to the route's exit.</summary>
    private void SkipJumps(Hero hero)
    {
        while (_next < _path.Steps.Count && _path.Steps[_next].Kind == PathStepKind.Teleport && _path.Steps[_next].Position == hero.Position)
        {
            _next++;
        }
    }

    private RouteStep? End(MoveResult reason)
    {
        Outcome = new MovementOutcome(_taken, reason, _state.FindHero(_path.Hero)?.Position == _path.Destination);
        return null;
    }

    private bool SpottedEnemy(HashSet<HeroId> known)
    {
        foreach (var hero in _state.Heroes)
        {
            if (!known.Contains(hero.Id) && _state.AreEnemies(_owner, hero.Owner) && _state.CanSee(_owner, hero))
            {
                return true;
            }
        }

        return false;
    }

    private HashSet<HeroId> VisibleEnemies() =>
        _state.Heroes.Where(h => _state.AreEnemies(_owner, h.Owner) && _state.CanSee(_owner, h)).Select(h => h.Id).ToHashSet();
}
