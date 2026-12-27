using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing;

/// <summary>
/// Turns and mirrors eligible objects on the grid (EDIT-6, ADR-252). A quarter turn is clockwise round the middle of the piece's box, so four
/// of them bring it back to its place; a mirroring is left to right in the box. The rules are placement's: every cell of the turned
/// shape on the map and on no other object or hero. The pieces turned together do not stand in each other's way where they were, only
/// where they come to lie. One call is one undo step; a piece keeps its id.
/// </summary>
internal sealed class SceneryTurner(EditorContext context)
{
    private Game.GameState Scenario => context.Scenario;

    public MoveCheck Check(IReadOnlyCollection<MapObject> pieces, bool mirror)
    {
        var result = pieces.Count == 0 ? EditResult.InvalidTarget : EditResult.Ok;
        var cells = new List<MoveCell>();
        var taken = new HashSet<MapPosition>();
        var moving = pieces.ToHashSet();
        foreach (var piece in pieces)
        {
            var (to, orientation) = Turned(piece, mirror);
            foreach (var (dx, dy, type) in piece.Definition.Footprint.Oriented(orientation).OccupiedCells)
            {
                var cell = to.Offset(dx, dy);
                var check = !taken.Add(cell) ? EditResult.Overlaps
                    : PlacementRules.Fits(Scenario, cell, type, moving, placing: piece.Kind);
                cells.Add(new MoveCell(cell, check == EditResult.Ok));
                if (result == EditResult.Ok)
                {
                    result = check;
                }
            }
        }

        return new MoveCheck(result, cells);
    }

    public EditResult Turn(string description, IReadOnlyCollection<MapObject> pieces, bool mirror)
    {
        if (Check(pieces, mirror).Result is var check && check != EditResult.Ok)
        {
            return check;
        }

        var before = pieces.Select(p => (Piece: p, p.Position, p.Orientation)).ToList();
        var after = pieces.Select(p => (Piece: p, Turned(p, mirror).Position, Turned(p, mirror).Orientation)).ToList();
        context.Run(description, () => Lay(after), () => Lay(before));
        return EditResult.Ok;
    }

    /// <summary>Where the piece's box comes to lie and how, after a quarter turn clockwise or a mirroring.</summary>
    private static (MapPosition Position, Orientation Orientation) Turned(MapObject piece, bool mirror)
    {
        if (mirror)
        {
            return (piece.Position, piece.Orientation.Flipped());
        }

        // The box swaps its sides round its middle; half an odd difference rounds towards 0 both ways, so the way back is exact.
        var (width, height) = (piece.Footprint.Width, piece.Footprint.Height);
        return (piece.Position.Offset((width - height) / 2, (height - width) / 2), piece is Scenery ? piece.Orientation.Rotated() : new Orientation(1 - piece.Orientation.Turns));
    }

    /// <summary>Gives the pieces their places and orientations; they keep their places in the scenario's order.</summary>
    private void Lay(List<(MapObject Piece, MapPosition Position, Orientation Orientation)> pieces)
    {
        // Together, through the map's index (ADR-451); told of in the scenario's order.
        var ordered = pieces.OrderBy(p => Scenario.Objects.ToList().IndexOf(p.Piece)).Select(p => (Turn: p, From: p.Piece.Position)).ToList();
        Scenario.MoveObjects([.. ordered.Select(p => new ObjectMove(p.Turn.Piece, p.Turn.Position, p.Turn.Orientation))]);
        ordered.ForEach(p => context.Publish(new MapObjectMoved(p.Turn.Piece.Id, p.From, p.Turn.Position)));
    }
}
