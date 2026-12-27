using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The marker sets the terrain of the arena battle. Champions stand beside it.
/// Older arenas have two fixed starting cells (ADR-097, ADR-100).
/// </summary>
public sealed class CombatPlace(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.CombatPlace)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";

    internal bool ClaimedFrom(MapPosition cell) => Footprint.IsAdjacent
        ? cell.Level == VisitPosition.Level && DirectionExtensions.FromOffset(cell.X - VisitPosition.X, cell.Y - VisitPosition.Y) is not null
        : cell == VisitPosition;

    /// <summary>The reserved attack cell on a two-cell legacy map.</summary>
    public MapPosition AttackCell => Footprint.OccupiedCells.FirstOrDefault(c => c.Cell == FootprintCell.Blocked) is var (dx, dy, cell) && cell == FootprintCell.Blocked
        ? Position.Offset(dx, dy) : VisitPosition;

    /// <summary>
    /// Prefer opposite sides of the marker, then any two distinct open neighbors. The editor tests the ground alone.
    /// On battle day neither start may displace a bystander or block a champion leaving a garrison.
    /// </summary>
    internal (MapPosition Attacker, MapPosition Defender)? Starts(GameState state, HeroId? attacker = null, HeroId? defender = null)
    {
        if (!Footprint.IsAdjacent)
        {
            return (AttackCell, VisitPosition);
        }

        ReadOnlySpan<Direction> order =
        [
            Direction.West, Direction.North, Direction.NorthWest, Direction.SouthWest,
            Direction.East, Direction.South, Direction.SouthEast, Direction.NorthEast,
        ];
        (MapPosition, MapPosition)? fallback = null;
        foreach (var direction in order)
        {
            var from = VisitPosition.Step(direction);
            if (!Open(from, attacker))
            {
                continue;
            }

            var opposite = VisitPosition.Step(direction.Opposite());
            if (Open(opposite, defender))
            {
                return (from, opposite);
            }

            if (fallback is null)
            {
                foreach (var other in order)
                {
                    var to = VisitPosition.Step(other);
                    if (to != from && Open(to, defender))
                    {
                        fallback = (from, to);
                        break;
                    }
                }
            }
        }

        return fallback;

        bool Open(MapPosition cell, HeroId? champion) =>
            state.Map.Contains(cell) && state.Terrains.IsPassable(state.Map.GetTerrain(cell)) &&
            state.ObjectCellAt(cell) is null && (champion is null || state.HeroAt(cell) is not { } hero || hero.Id == champion);
    }
}
