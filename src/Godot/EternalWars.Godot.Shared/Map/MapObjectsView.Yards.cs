using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    // Only hamlets use neighbouring ground. Defer until all known footprints have been indexed,
    // including those drawn later in a sliced build or newly remembered by the next viewer.
    private sealed record Yard(KnownObject Owner, Transform3D Place, CornerArea Area)
    {
        public List<(CellBatch Batch, int Slot)> Pieces { get; } = [];

        public void Clear()
        {
            foreach (var (batch, slot) in Pieces)
            {
                batch.Remove(slot);
            }

            Pieces.Clear();
        }
    }

    private readonly Dictionary<MapObjectId, Yard> _yards = [];
    private CornerArea _yardChanges = new(0, 0, -1, -1);

    private void RegisterYard(KnownObject known, IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)>? dressed)
    {
        if (dressed is not { Count: > 0 } || !HamletYard.Supports(known.Definition.Id))
        {
            return;
        }

        var at = known.Position;
        var area = new CornerArea(at.X, at.Y, at.X + known.Footprint.Width, at.Y + known.Footprint.Height).Grow(3);
        _yards[known.Id] = new Yard(known, dressed[0].Place, area);
        MarkYard(at);
    }

    private void RemoveYard(MapObjectId id)
    {
        if (_yards.Remove(id, out var yard))
        {
            yard.Clear();
            Ground?.SetApproach(id, null);
        }
    }

    private void MarkYard(MapPosition tile)
    {
        if (_yards.Count != 0 && tile.Level == _level)
        {
            var a = _yardChanges;
            _yardChanges = a.IsEmpty ? new CornerArea(tile.X, tile.Y, tile.X + 1, tile.Y + 1)
                : new CornerArea(Math.Min(tile.X, a.Left), Math.Min(tile.Y, a.Top), Math.Max(tile.X + 1, a.Right), Math.Max(tile.Y + 1, a.Bottom));
            QueueUpload();
        }
    }

    private void RefreshYards()
    {
        foreach (var yard in _yards.Values)
        {
            MarkYard(yard.Owner.Position);
        }
    }

    private void FollowYards(IEventSubscriber events)
    {
        void ChangedTiles(IReadOnlyList<MapPosition> tiles)
        {
            foreach (var tile in tiles)
            {
                MarkYard(tile);
            }
        }

        this.SubscribeWhileInTree<TilesRevealed>(events, e =>
        {
            if (e.Player == _context.Viewer)
            {
                ChangedTiles(e.Positions);
            }
        });
        this.SubscribeWhileInTree<RoadsPainted>(events, e => ChangedTiles(e.Positions));
        this.SubscribeWhileInTree<RiversPainted>(events, e => ChangedTiles(e.Positions));
        this.SubscribeWhileInTree<TerrainPainted>(events, e => ChangedTiles(e.Positions));
        this.SubscribeWhileInTree<GroundHeightsChanged>(events, e =>
        {
            if (e.Level == _level)
            {
                RefreshYards();
            }
        });
    }

    private void DrawYards()
    {
        if (_yardChanges.IsEmpty)
        {
            return;
        }

        foreach (var yard in _yards.Values)
        {
            if (!yard.Area.Overlaps(_yardChanges))
            {
                continue;
            }

            yard.Clear();
            var layout = new HamletYard(_context, _objectsAt, yard.Owner, yard.Place);
            Ground?.SetApproach(yard.Owner.Id, layout.Approach());
            foreach (var part in layout.Draw())
            {
                var tile = MapSpace.ToMap(part.At, _level);
                var snow = _context.State.Map.Contains(tile) && SnowCover.Frozen(_context.State.Map.GetTerrain(tile));
                yard.Pieces.Add(Piece(part.Shape, part.Size, part.Basis, part.At, part.Colour, snow));
            }

            if (layout.Cart is { } cart)
            {
                YardArt(yard, "scenery.relic.caravan-cart", cart, 0.84f, Colors.White);
            }

            foreach (var p in layout.Grain)
            {
                YardArt(yard, "scenery.scrub.rye-scarp", p, 0.56f, new Color(1.3f, 1.08f, 0.74f));
            }
        }

        _yardChanges = new CornerArea(0, 0, -1, -1);
    }

    private void YardArt(Yard yard, string row, Vector3 p, float width, Color tint)
    {
        if (SceneryArt.Default.OfRow(row) is not { } art || _scenery.FindArt(art) is not { } model)
        {
            return;
        }

        var span = Math.Max(model.Bounds.Size.X, model.Bounds.Size.Z);
        var scale = width / Math.Max(0.01f, span);
        var basis = new Basis(Vector3.Up, p.X * 5 + p.Z).Scaled(Vector3.One * scale);
        var foot = p - (Vector3.Up * ((model.Bounds.Position.Y * scale) + 0.026f));
        AddArt(model, new Transform3D(basis, foot), tint, yard.Pieces);
    }
}
