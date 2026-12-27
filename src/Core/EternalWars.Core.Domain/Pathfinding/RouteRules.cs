using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Pathfinding;

/// <summary>What a route knows of the map: the one mode of <see cref="RouteRules"/>.</summary>
public enum RouteView
{
    /// <summary>
    /// What the hero's owner knows (ADR-542): only explored ground, the map's objects as the owner last saw them (<see cref="RouteMap"/>), and
    /// only heroes the owner can see stand in the way (an unseen hero is run into). The game's routes (<c>respectFog</c>), and the AI's own routes
    /// and exploring.
    /// </summary>
    Owner,

    /// <summary>
    /// The map as it is: every tile, every object as it stands, and every hero stands in the way. The editor's Measure tool, the map analysis's
    /// scout, and the AI's estimate of where an enemy hero can go in a day (the AI does not know the enemy's fog, so it assumes the enemy knows
    /// the ground).
    /// </summary>
    Full,
}

/// <summary>What a route does once it stands on a tile (<see cref="RouteRules.After"/>).</summary>
internal enum Onward
{
    /// <summary>Walks on to the neighbouring tiles.</summary>
    Walk,

    /// <summary>A guarded tile: the encounter happens there, so the route ends; only the step onto a guarding monster goes on (ADR-040).</summary>
    Guarded,

    /// <summary>An entrance: visiting is mandatory, so the route ends there (ADR-013).</summary>
    Visit,

    /// <summary>A gate's entrance: the hero is moved on to the gate's exit (<see cref="RouteRules.TeleportExit"/>) for nothing.</summary>
    Teleport,
}

/// <summary>Whether a route may end on a tile, and how (<see cref="RouteRules.TargetKind(RouteMap, Hero, MapPosition)"/>).</summary>
internal enum RouteEnd
{
    /// <summary>The hero steps onto the tile and stands there.</summary>
    Plain,

    /// <summary>The final step targets a hero, barring quest object or blocked interaction cell from beside it.</summary>
    Encounter,
}

/// <summary>
/// The one movement passability rule of the adventure map, which every search over it asks: the game's routes (<see cref="PathFinder.FindPath"/>,
/// its cost maps), the AI's exploring and its threat map (an enemy's day of reach, <see cref="PathFinder.DayReach"/>). The only mode is what the
/// route knows (<see cref="RouteView"/>), which is the map of objects it reads (<see cref="RouteMap"/>); what a caller wants of the tiles (a
/// frontier, a day's reach) is the caller's.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A tile can be <b>stood on</b> (<see cref="Passable(RouteMap, Hero, MapPosition)"/>): on the map, passable terrain, no blocked object
/// cell, not barred (a border post the hero's player has no key for, ADR-071; a Quest Guard, or a Quest Gate whose quest the hero does not meet,
/// EVT-5), known ground (<see cref="RouteView.Owner"/>), and no hero in the way.</item>
/// <item>A tile that cannot be stood on may still be <b>a route's target</b> (<see cref="TargetKind(RouteMap, Hero, MapPosition)"/>): a hero the
/// mover knows of that is not an ally, or a barring quest object, which the last step bumps into.</item>
/// <item>Standing on a tile, a route <b>goes on</b> as <see cref="After"/> says: a guarded tile ends it (only the step onto a guarding monster,
/// <see cref="GuardEdge"/>, goes on); an entrance ends it unless the object is harmless to walk over (<see cref="MapObjectKinds.EndsRoute"/>) or is
/// an own or allied garrison (a pass, ADR-070); a gate's entrance moves the hero to its exit, when the exit can be stood on. A tile reached by a
/// gate's jump may be walked away from (its own visit already happened).</item>
/// <item>The route's first tile (where the hero stands) is left freely.</item>
/// </list>
/// Under <see cref="RouteView.Owner"/> every object above is the one the owner remembers: a monster beaten out of sight still guards, a pile taken
/// still ends the route, a monster or anything else that appeared unseen is not there, a garrison flies the flag it was seen with, a border
/// guard that left unseen still bars. The hero that walks the route meets the map as it is (<see cref="HeroMovementService.MoveAlong"/>).
/// </remarks>
internal static class RouteRules
{
    /// <summary>The view a <c>respectFog</c> flag stands for.</summary>
    public static RouteView ViewOf(bool respectFog) => respectFog ? RouteView.Owner : RouteView.Full;

    /// <summary><see cref="Passable(RouteMap, Hero, MapPosition)"/> on the map <paramref name="hero"/>'s route reads in <paramref name="view"/>.</summary>
    public static bool Passable(GameState state, Hero hero, MapPosition tile, RouteView view) => Passable(RouteMap.Of(state, hero.Owner, view), hero, tile);

    /// <summary>Whether a route may step onto <paramref name="tile"/> and stand there (pass over it, or end there).</summary>
    public static bool Passable(RouteMap map, Hero hero, MapPosition tile)
    {
        var state = map.State;
        if (MovementRules.CheckGround(state, tile) != MoveResult.Moved)
        {
            return false;
        }

        var cell = map.CellAt(tile);
        return cell is not { Cell: FootprintCell.Blocked or FootprintCell.Adjacent } && !BarredByPost(state, hero, cell) && !BarredByQuest(map, hero, cell) &&
            (map.View == RouteView.Full || state.Fog.IsExplored(hero.Owner, tile)) &&
            (state.HeroAt(tile) is not { } other || !IsKnown(state, hero, other, map.View));
    }

    // A linked one-way portal can be a paid intermediate step followed by a jump,
    // even though the hero may never stand or land on its entrance.
    public static bool CanApproachPortal(RouteMap map, Hero hero, MapPosition tile) =>
        map.CellAt(tile) is { Cell: FootprintCell.Adjacent, Kind: MapObjectKind.OneWayGateEntrance } entrance
        && (map.View == RouteView.Full || map.State.Fog.IsExplored(hero.Owner, tile))
        && MovementRules.CheckGround(map.State, tile) == MoveResult.Moved
        && entrance.Object(map.State)?.TeleportTarget is not null;

    /// <summary>Whether the route knows of <paramref name="other"/>: always with <see cref="RouteView.Full"/>, else when the owner can see it.</summary>
    public static bool IsKnown(GameState state, Hero hero, Hero other, RouteView view) => view == RouteView.Full || state.CanSee(hero.Owner, other);

    /// <summary><see cref="TargetKind(RouteMap, Hero, MapPosition)"/> on the map <paramref name="hero"/>'s route reads in <paramref name="view"/>.</summary>
    public static RouteEnd? TargetKind(GameState state, Hero hero, MapPosition tile, RouteView view) => TargetKind(RouteMap.Of(state, hero.Owner, view), hero, tile);

    /// <summary>
    /// Whether a route may end on <paramref name="tile"/>, and how: null when it may not (a tile no hero can stand on, unknown ground, or an
    /// allied hero on it); <see cref="RouteEnd.Encounter"/> when the last step bumps into what stands there.
    /// </summary>
    public static RouteEnd? TargetKind(RouteMap map, Hero hero, MapPosition tile)
    {
        var state = map.State;
        if (MovementRules.CheckGround(state, tile) != MoveResult.Moved || (map.View == RouteView.Owner && !state.Fog.IsExplored(hero.Owner, tile)))
        {
            return null;
        }

        var cell = map.CellAt(tile);
        if (cell is { Cell: FootprintCell.Blocked })
        {
            return null;
        }

        var kind = RouteEnd.Plain;
        if (state.HeroAt(tile) is { } targetHero && IsKnown(state, hero, targetHero, map.View))
        {
            if (MovementRules.Classify(state, hero.Owner, targetHero) == HeroEncounter.Ally)
            {
                return null;
            }

            kind = RouteEnd.Encounter;
        }

        return cell is { Cell: FootprintCell.Adjacent } || BarredByQuest(map, hero, cell) ? RouteEnd.Encounter : kind;
    }

    /// <summary><see cref="StandsInTheWay(RouteMap, Hero, MapPosition)"/> on the map <paramref name="hero"/>'s route reads in <paramref name="view"/>.</summary>
    public static bool StandsInTheWay(GameState state, Hero hero, MapPosition tile, RouteView view) =>
        StandsInTheWay(RouteMap.Of(state, hero.Owner, view), hero, tile);

    /// <summary>A tile a route may step into only as its target: a hero, an adjacent interaction or a barring quest object.</summary>
    public static bool StandsInTheWay(RouteMap map, Hero hero, MapPosition tile) =>
        (map.State.HeroAt(tile) is { } other && IsKnown(map.State, hero, other, map.View))
        || (map.CellAt(tile) is { } cell && (cell.Cell == FootprintCell.Adjacent || BarredByQuest(map, hero, cell)));

    /// <summary>
    /// What a route standing on <paramref name="tile"/> (not its first tile) does next, and the gate's id for <see cref="Onward.Teleport"/>.
    /// <paramref name="teleported"/>: the route arrived by a gate's jump, so the tile's visit already happened. <paramref name="pastGuards"/>: a
    /// guarded tile is judged by what stands on it (the map analysis's scout, which fights and walks on, ADR-263).
    /// </summary>
    public static (Onward Onward, MapObjectId? Gate) After(RouteMap map, Hero hero, MapPosition tile, bool teleported, bool pastGuards = false)
    {
        if (!pastGuards && map.IsGuarded(tile))
        {
            return (Onward.Guarded, null);
        }

        if (teleported || map.CellAt(tile) is not { Cell: FootprintCell.Visit or FootprintCell.Adjacent } entered)
        {
            return (Onward.Walk, null);
        }

        // Only gates have a link; it is the map's, so it is read from the gate with that id, a remembered gate's too.
        if (entered.Kind is MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance && entered.Object(map.State)?.TeleportTarget is not null)
        {
            return (Onward.Teleport, entered.Id);
        }

        if (entered.Cell == FootprintCell.Adjacent)
        {
            return (Onward.Visit, null);
        }

        // A mine's own defenders still stop the route. An independent stack is already the top cell.
        if (!pastGuards && entered.MineGuarded)
        {
            return (Onward.Visit, null);
        }

        // Own and allied garrisons are passes (ADR-070), by the flag the route knows.
        return MapObjectKinds.EndsRoute(entered.Kind)
            && !(entered.Kind == MapObjectKind.Garrison && MapGarrison.LetsThrough(map.State, entered.Owner, hero.Owner))
            ? (Onward.Visit, null)
            : (Onward.Walk, null);
    }

    /// <summary><see cref="WalksOver(RouteMap, Hero, MapPosition)"/> on the map <paramref name="hero"/>'s route reads in <paramref name="view"/>.</summary>
    public static bool WalksOver(GameState state, Hero hero, MapPosition tile, RouteView view) => WalksOver(RouteMap.Of(state, hero.Owner, view), hero, tile);

    /// <summary>
    /// Whether a route may walk over <paramref name="tile"/> and on: stand there (<see cref="Passable(RouteMap, Hero, MapPosition)"/>) and walk
    /// on (<see cref="After"/>).
    /// </summary>
    public static bool WalksOver(RouteMap map, Hero hero, MapPosition tile) =>
        Passable(map, hero, tile) && After(map, hero, tile, teleported: false).Onward == Onward.Walk;

    /// <summary>
    /// Whether the steps of <paramref name="path"/> from <paramref name="next"/> on are still a route on <paramref name="map"/> for the hero standing
    /// on the step before (left freely, as a route's first tile): each tile may be stood on and walked on (or jumps on by a gate, or is the guarded
    /// tile before a last step onto its monster), and the last may end a route. A walk asks it when what the owner remembers changed under it.
    /// </summary>
    public static bool Holds(RouteMap map, Hero hero, HeroPath path, int next)
    {
        var steps = path.Steps;
        var last = steps.Count - 1;
        for (var i = next; i <= last; i++)
        {
            var step = steps[i];
            if (step.Kind == PathStepKind.FlyOver)
            {
                if (!hero.IsFlying || i == last || !Flight.InTransit(map, hero, step.Position))
                {
                    return false;
                }

                continue;
            }

            var teleported = step.Kind == PathStepKind.Teleport;
            if (i == last)
            {
                return teleported ? Passable(map, hero, step.Position) : TargetKind(map, hero, step.Position) is not null;
            }

            if (!Passable(map, hero, step.Position) && !CanApproachPortal(map, hero, step.Position))
            {
                return false;
            }

            var onward = (hero.IsFlying && steps[i + 1].Day == 0
                ? Flight.After(map, hero, step.Position, teleported)
                : After(map, hero, step.Position, teleported)).Onward;
            var fits = onward switch
            {
                Onward.Walk => steps[i + 1].Kind != PathStepKind.Teleport,
                Onward.Teleport => steps[i + 1].Kind == PathStepKind.Teleport,
                Onward.Guarded => i + 1 == last && GuardEdge(map, step.Position, steps[last].Position) is not null,
                _ => false,
            };
            if (!fits)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Where the gate <paramref name="gate"/> delivers heroes (the map's link, <see cref="GameState.TeleportDestination"/>), or null.</summary>
    public static MapPosition? Destination(GameState state, MapObjectId gate) => state.FindObject(gate) is { } found ? state.TeleportDestination(found) : null;

    /// <summary>Where the gate <paramref name="gate"/> takes a hero who walks in, when the hero may stand there.</summary>
    public static MapPosition? TeleportExit(RouteMap map, Hero hero, MapObjectId gate) =>
        Destination(map.State, gate) is { } exit && Passable(map, hero, exit) ? exit : null;

    /// <summary>
    /// The step from a guarded <paramref name="tile"/> onto <paramref name="monster"/>, when a monster guarding the tile is visited there: the one
    /// step a route may take out of a guarded tile (clicking a monster routes up to it, HoMM3).
    /// </summary>
    public static Direction? GuardEdge(RouteMap map, MapPosition tile, MapPosition monster)
    {
        // A monster guards the tiles around its own, so one guarding the tile and visited at the monster's tile stands there, a step away.
        if (monster.Level != tile.Level || DirectionExtensions.FromOffset(monster.X - tile.X, monster.Y - tile.Y) is not { } toMonster)
        {
            return null;
        }

        return map.CellAt(monster) is { Kind: MapObjectKind.Monster } guard && guard.VisitPosition == monster ? toMonster : null;
    }

    /// <summary>
    /// The monsters the map knows of guarding <paramref name="tile"/> (on its eight neighbours, lowest id first, as <see cref="GameState.GuardsOf"/>
    /// gives the live ones), written into <paramref name="into"/> (room for eight); how many. For a search, which asks it of every guarded tile it
    /// settles.
    /// </summary>
    public static int GuardsOf(RouteMap map, MapPosition tile, RouteCell[] into)
    {
        var count = 0;
        if (!map.IsGuarded(tile))
        {
            return count;
        }

        foreach (var direction in DirectionExtensions.All)
        {
            if (map.CellAt(tile.Step(direction)) is not { Kind: MapObjectKind.Monster } monster)
            {
                continue;
            }

            // In by id, after the equal ones (the order of a stable sort).
            var at = count++;
            for (; at > 0 && into[at - 1].Id.Value > monster.Id.Value; at--)
            {
                into[at] = into[at - 1];
            }

            into[at] = monster;
        }

        return count;
    }

    /// <summary>A border post the route knows of on the cell bars the hero's player (no key of its colour, ADR-071).</summary>
    private static bool BarredByPost(GameState state, Hero hero, RouteCell? cell) =>
        cell is { Kind: MapObjectKind.BorderPost } post && BorderRules.Bars(state, hero.Owner, post.Definition.Colour!.Value);

    /// <summary>
    /// A Quest Guard always stops the route. An owner may plan through a Quest Gate only from remembered information (ADR-686).
    /// </summary>
    private static bool BarredByQuest(RouteMap map, Hero hero, RouteCell? cell) =>
        cell is { Kind: MapObjectKind.QuestGuard } || cell is { Kind: MapObjectKind.QuestGate } gate
        && (map.View == RouteView.Owner
            ? !QuestRules.CanPlanThrough(map.State, hero, gate.Id)
            : gate.Object(map.State) is not QuestSite live || !QuestRules.Meets(map.State, hero, live));
}
