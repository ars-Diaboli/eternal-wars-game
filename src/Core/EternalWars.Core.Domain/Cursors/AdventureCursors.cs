using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;

namespace EternalWars.Core.Domain.Cursors;

/// <summary>What a hero does at the end of its route, shown over the route's last step (<see cref="AdventureCursors.RouteEndOf"/>).</summary>
public enum RouteEnd
{
    /// <summary>A plain move: no mark.</summary>
    None,
    Attack,
    Visit,

    /// <summary>A resource pile, a treasure chest or an artifact on the ground.</summary>
    PickUp,
    EnterTown,

    /// <summary>One of the player's own heroes: the exchange.</summary>
    MeetHero,
}

/// <summary>
/// Which cursor the adventure map shows (ADR-204, cursor-prompts.md): the horse for where the chosen hero can go and what it would do there,
/// the helmet and the keep to select, the spell cursor while an adventure spell waits for its cell. It reads only what
/// the viewing player may know: heroes it sees, objects as it last saw them.
/// </summary>
public static class AdventureCursors
{
    /// <summary>Resolve the pointed footprint before looking up either travel days or a route.</summary>
    public static MapPosition RouteTarget(GameState state, PlayerId viewer, MapPosition cell)
    {
        if (!state.Map.Contains(cell) || !state.Fog.IsExplored(viewer, cell)
            || state.HeroAt(cell) is { } hero && state.CanSee(viewer, hero))
        {
            return cell;
        }

        return state.Memory.At(viewer, cell) is { Footprint.HasVisit: true } known ? known.VisitPosition : cell;
    }

    /// <summary>
    /// The cursor over <paramref name="cell"/> for <paramref name="viewer"/>, with <paramref name="selected"/> the chosen hero (null: none) and
    /// <paramref name="path"/> its route there (null: no route; the front-end finds it, <c>HeroMovementService.FindPath</c>).
    /// <paramref name="spellAimed"/>: an adventure spell waits for its cell.
    /// </summary>
    public static CursorChoice For(GameState state, PlayerId viewer, HeroId? selected, MapPosition cell, HeroPath? path, bool spellAimed) =>
        ForHover(state, viewer, selected, cell, path?.Turns, spellAimed);

    public static CursorChoice ForHover(GameState state, PlayerId viewer, HeroId? selected, MapPosition cell, int? turns, bool spellAimed)
    {
        if (spellAimed)
        {
            return GameCursor.AdventureSpell;
        }

        if (!state.Map.Contains(cell) || !state.Fog.IsExplored(viewer, cell))
        {
            return selected is null ? GameCursor.Pointer : GameCursor.Blocked;
        }

        var reach = selected is not null && turns is not null;
        var days = turns ?? 1;
        if (state.HeroAt(cell) is { } hero && state.CanSee(viewer, hero))
        {
            if (hero.Owner == viewer || state.AreAllies(viewer, hero.Owner))
            {
                return reach && hero.Owner == viewer && hero.Id != selected ? new CursorChoice(GameCursor.Exchange, days) : GameCursor.SelectHero;
            }

            return reach ? new CursorChoice(GameCursor.Attack, days) : selected is null ? GameCursor.Pointer : GameCursor.Blocked;
        }

        return Ground(state, viewer, selected, cell, reach, days);
    }

    private static CursorChoice Ground(GameState state, PlayerId viewer, HeroId? selected, MapPosition cell, bool reach, int days)
    {
        if (state.Memory.At(viewer, cell) is { } known)
        {
            // What the player remembers, never the live object: what became of it out of sight must not show.
            var kind = known.Definition.Kind;
            var own = known.Owner is { } owner && (owner == viewer || state.AreAllies(viewer, owner));
            if (kind == MapObjectKind.Town)
            {
                return own && known.Owner == viewer && reach ? new CursorChoice(GameCursor.EnterTown, days)
                    : own ? GameCursor.SelectTown
                    : reach ? new CursorChoice(GameCursor.Attack, days)
                    : selected is null ? GameCursor.Pointer : GameCursor.Blocked;
            }

            if ((!known.Footprint.HasVisit || known.VisitPosition != cell) && kind != MapObjectKind.Monster)
            {
                return selected is null ? GameCursor.Pointer : GameCursor.Blocked;
            }

            return !reach ? (selected is null ? GameCursor.Pointer : GameCursor.Blocked)
                : new CursorChoice(kind == MapObjectKind.Monster ? GameCursor.Attack : GameCursor.Visit, days);
        }

        return selected is null ? GameCursor.Pointer : reach ? new CursorChoice(GameCursor.Move, days) : GameCursor.Blocked;
    }

    /// <summary>
    /// What the hero does at the end of <paramref name="path"/>, for the mark over the route's last step (ADR-309): as the cursor there says, with
    /// a pile, a chest or an artifact the player remembers there told apart from other visits as a pick-up; a plain move shows nothing.
    /// </summary>
    public static RouteEnd RouteEndOf(GameState state, PlayerId viewer, HeroPath path)
    {
        var cell = path.Destination;
        return For(state, viewer, path.Hero, cell, path, spellAimed: false).Cursor switch
        {
            GameCursor.Attack => RouteEnd.Attack,
            GameCursor.EnterTown => RouteEnd.EnterTown,
            GameCursor.Exchange => RouteEnd.MeetHero,
            GameCursor.Visit => state.Memory.At(viewer, cell)?.Definition.Kind is MapObjectKind.ResourcePile or MapObjectKind.TreasureChest or MapObjectKind.Artifact
                ? RouteEnd.PickUp : RouteEnd.Visit,
            _ => RouteEnd.None,
        };
    }
}
