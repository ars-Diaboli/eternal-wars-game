using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Pathfinding;

/// <summary>What a route knows of the map: the one mode of <see cref="RouteRules"/>.</summary>
public enum RouteView
{
    /// <summary>
    /// What the hero's owner knows: only explored ground, and only heroes the owner can see stand in the way (an unseen hero is run into). The
    /// game's routes (<c>respectFog</c>), and the AI's own routes and exploring.
    /// </summary>
    Owner,

    /// <summary>
    /// The map as it is: every tile, and every hero stands in the way. The editor's Measure tool, the map analysis's scout, and the AI's estimate of
    /// where an enemy hero can go in a day (the AI does not know the enemy's fog, so it assumes the enemy knows the ground).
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

/// <summary>Whether a route may end on a tile, and how (<see cref="RouteRules.TargetKind"/>).</summary>
internal enum RouteEnd
{
    /// <summary>The hero steps onto the tile and stands there.</summary>
    Plain,

    /// <summary>The last step bumps into what stands there: a hero the mover knows of (a meeting or a battle), or a barring quest object (EVT-5).</summary>
    Encounter,
}

/// <summary>
/// The one movement passability rule of the adventure map, which every search over it asks: the game's routes (<see cref="PathFinder.FindPath"/>,
/// its cost maps), the AI's exploring and its threat map (an enemy's day of reach, <see cref="PathFinder.DayReach"/>). The only mode is what the
/// route knows (<see cref="RouteView"/>); what a caller wants of the tiles (a frontier, a day's reach) is the caller's.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A tile can be <b>stood on</b> (<see cref="Passable"/>): on the map, passable terrain, no blocked object cell, not barred (a border post
/// the hero's player has no key for, ADR-071; a Quest Guard, or a Quest Gate whose quest the hero does not meet, EVT-5), known ground
/// (<see cref="RouteView.Owner"/>), and no hero in the way.</item>
/// <item>A tile that cannot be stood on may still be <b>a route's target</b> (<see cref="TargetKind"/>): a hero the mover knows of that is not an
/// ally, or a barring quest object, which the last step bumps into.</item>
/// <item>Standing on a tile, a route <b>goes on</b> as <see cref="After"/> says: a guarded tile ends it (only the step onto a guarding monster,
/// <see cref="GuardEdge"/>, goes on); an entrance ends it unless the object is harmless to walk over (<see cref="MapObject.EndsRoute"/>) or is
/// an own or allied garrison (a pass, ADR-070); a gate's entrance moves the hero to its exit, when the exit can be stood on. A tile reached by a
/// gate's jump may be walked away from (its own visit already happened).</item>
/// <item>The route's first tile (where the hero stands) is left freely.</item>
/// </list>
/// </remarks>
internal static class RouteRules
{
    /// <summary>The view a <c>respectFog</c> flag stands for.</summary>
    public static RouteView ViewOf(bool respectFog) => respectFog ? RouteView.Owner : RouteView.Full;

    /// <summary>Whether a route may step onto <paramref name="tile"/> and stand there (pass over it, or end there).</summary>
    public static bool Passable(GameState state, Hero hero, MapPosition tile, RouteView view) =>
        MovementRules.CheckTile(state, tile) == MoveResult.Moved &&
        BorderRules.Barring(state, hero.Owner, tile) is null &&
        QuestRules.Barring(state, hero, tile) is null &&
        (view == RouteView.Full || state.Fog.IsExplored(hero.Owner, tile)) &&
        (state.HeroAt(tile) is not { } other || !IsKnown(state, hero, other, view));

    /// <summary>Whether the route knows of <paramref name="other"/>: always with <see cref="RouteView.Full"/>, else when the owner can see it.</summary>
    public static bool IsKnown(GameState state, Hero hero, Hero other, RouteView view) => view == RouteView.Full || state.CanSee(hero.Owner, other);

    /// <summary>
    /// Whether a route may end on <paramref name="tile"/>, and how: null when it may not (a tile no hero can stand on, unknown ground, or an
    /// allied hero on it); <see cref="RouteEnd.Encounter"/> when the last step bumps into what stands there.
    /// </summary>
    public static RouteEnd? TargetKind(GameState state, Hero hero, MapPosition tile, RouteView view)
    {
        if (MovementRules.CheckTile(state, tile) != MoveResult.Moved || (view == RouteView.Owner && !state.Fog.IsExplored(hero.Owner, tile)))
        {
            return null;
        }

        var kind = RouteEnd.Plain;
        if (state.HeroAt(tile) is { } targetHero && IsKnown(state, hero, targetHero, view))
        {
            if (MovementRules.Classify(state, hero.Owner, targetHero) == HeroEncounter.Ally)
            {
                return null;
            }

            kind = RouteEnd.Encounter;
        }

        return QuestRules.Barring(state, hero, tile) is not null ? RouteEnd.Encounter : kind;
    }

    /// <summary>A tile a route may step into only as its target: a hero it knows of, or a barring quest object (EVT-5).</summary>
    public static bool StandsInTheWay(GameState state, Hero hero, MapPosition tile, RouteView view) =>
        (state.HeroAt(tile) is { } other && IsKnown(state, hero, other, view)) || QuestRules.Barring(state, hero, tile) is not null;

    /// <summary>
    /// What a route standing on <paramref name="tile"/> (not its first tile) does next, and the gate for <see cref="Onward.Teleport"/>.
    /// <paramref name="teleported"/>: the route arrived by a gate's jump, so the tile's visit already happened. <paramref name="pastGuards"/>: a
    /// guarded tile is judged by what stands on it (the map analysis's scout, which fights and walks on, ADR-263).
    /// </summary>
    public static (Onward Onward, MapObject? Gate) After(GameState state, Hero hero, MapPosition tile, bool teleported, bool pastGuards = false)
    {
        if (!pastGuards && state.IsGuarded(tile))
        {
            return (Onward.Guarded, null);
        }

        if (teleported || state.ObjectCellAt(tile) is not { Cell: FootprintCell.Visit, Object: var entered })
        {
            return (Onward.Walk, null);
        }

        if (entered.TeleportTarget is not null)
        {
            return (Onward.Teleport, entered);
        }

        // Own and allied garrisons are passes (ADR-070).
        return entered.EndsRoute && !(entered is MapGarrison garrison && garrison.LetsThrough(state, hero.Owner)) ? (Onward.Visit, null) : (Onward.Walk, null);
    }

    /// <summary>Whether a route may walk over <paramref name="tile"/> and on: stand there (<see cref="Passable"/>) and walk on (<see cref="After"/>).</summary>
    public static bool WalksOver(GameState state, Hero hero, MapPosition tile, RouteView view) =>
        Passable(state, hero, tile, view) && After(state, hero, tile, teleported: false).Onward == Onward.Walk;

    /// <summary>Where <paramref name="gate"/> takes a hero who walks in, when the hero may stand there.</summary>
    public static MapPosition? TeleportExit(GameState state, Hero hero, MapObject gate, RouteView view) =>
        state.TeleportDestination(gate) is { } exit && Passable(state, hero, exit, view) ? exit : null;

    /// <summary>
    /// The step from a guarded <paramref name="tile"/> onto <paramref name="monster"/>, when a monster guarding the tile is visited there: the one
    /// step a route may take out of a guarded tile (clicking a monster routes up to it, HoMM3).
    /// </summary>
    public static Direction? GuardEdge(GameState state, MapPosition tile, MapPosition monster) =>
        state.GuardsOf(tile).Any(m => m.VisitPosition == monster) &&
        DirectionExtensions.FromOffset(monster.X - tile.X, monster.Y - tile.Y) is { } toMonster &&
        monster.Level == tile.Level
            ? toMonster
            : null;
}
