using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;

namespace EternalWars.Core.Domain.Game;

/// <summary>A null target clears the plan. Selection is remembered for each player independently.</summary>
public readonly record struct HeroRoutePlan(PlayerId Player, HeroId Hero, MapPosition? Target, bool Selected);

/// <summary>Map selections for one session. Rebuild routes from destinations on demand (ADR-771, ADR-772).</summary>
public sealed class HeroRoutePlans(GameSession session)
{
    private readonly Dictionary<(PlayerId Player, HeroId Hero), (MapPosition Tile, MapObjectId? Adjacent)> _targets = [];
    private readonly Dictionary<PlayerId, HeroId> _selected = [];

    public event Action<HeroRoutePlan>? Changed;

    public void Select(PlayerId player, HeroId hero)
    {
        if (_selected.TryGetValue(player, out var current) && current == hero) return;
        _selected[player] = hero;
        Changed?.Invoke(new(player, hero, Destination(player, hero), true));
    }

    /// <summary>Copy before background writes. A blocked destination may become reachable again.</summary>
    public HeroRoutePlan[] Snapshot(PlayerId? only = null) =>
        [.. _targets.Where(pair => (only is null || pair.Key.Player == only)
                && Valid(pair.Key.Player, pair.Key.Hero, pair.Value.Tile))
            .Select(pair => new HeroRoutePlan(pair.Key.Player, pair.Key.Hero, pair.Value.Tile,
                _selected.TryGetValue(pair.Key.Player, out var hero) && hero == pair.Key.Hero))];

    private bool Valid(PlayerId player, HeroId hero, MapPosition? target) =>
        session.State.FindHero(hero) is { } rider && rider.Owner == player
        && (target is null || (session.State.Map.Contains(target.Value) && rider.Position != target));

    // Restoring a file or receiving the owner's update must not send it back.
    public void Restore(HeroRoutePlan plan)
    {
        if (!Valid(plan.Player, plan.Hero, plan.Target)) return;
        if (plan.Selected) _selected[plan.Player] = plan.Hero;
        if (plan.Target is { } target) Remember(plan.Player, plan.Hero, target);
        else _targets.Remove((plan.Player, plan.Hero));
    }

    public HeroId? ForTurn(PlayerId player) =>
        _selected.TryGetValue(player, out var hero) && _targets.ContainsKey((player, hero))
            && session.State.HeroesOf(player).Any(h => h.Id == hero) ? hero : null;

    public void Forget(PlayerId player, HeroId hero)
    {
        if (_targets.Remove((player, hero))) Changed?.Invoke(new(player, hero, null, false));
    }

    public HeroPath? Plan(PlayerId player, HeroId hero, MapPosition target)
    {
        Remember(player, hero, target);
        var path = Remaining(player, hero);
        if (path is null) Forget(player, hero);
        else Changed?.Invoke(new(player, hero, target, ForTurn(player) == hero));
        return path;
    }

    public MapPosition? Destination(PlayerId player, HeroId hero) =>
        _targets.TryGetValue((player, hero), out var target) ? target.Tile : null;

    // A LAN update may already have removed the object by the time its visit arrives.
    private void Remember(PlayerId player, HeroId hero, MapPosition target)
    {
        var cell = RouteMap.Of(session.State, player, RouteView.Owner).CellAt(target);
        _targets[(player, hero)] = (target, cell is { Cell: FootprintCell.Adjacent } point ? point.Id : null);
    }

    internal void Visited(MapObjectVisited visit)
    {
        if (_targets.Count > 0 && session.State.FindHero(visit.Hero) is { } hero
            && _targets.TryGetValue((hero.Owner, visit.Hero), out var target) && target.Adjacent == visit.Object)
        {
            Forget(hero.Owner, visit.Hero);
        }
    }

    public HeroPath? Remaining(PlayerId player, HeroId hero)
    {
        if (Destination(player, hero) is not { } target) return null;
        var rider = session.State.FindHero(hero);
        if (rider is null || rider.Owner != player || rider.Position == target)
        {
            Forget(player, hero);
            return null;
        }

        // A temporary obstruction or the end of Fly can make a remembered destination unreachable.
        return session.Queries.FindPath(hero, target) is { Steps.Count: > 0 } path ? path : null;
    }
}
