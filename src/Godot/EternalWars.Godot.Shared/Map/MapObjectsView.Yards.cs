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
    // Hamlets use neighbouring ground. Defer until all known footprints have been indexed,
    // including those drawn later in a sliced build or newly remembered by the next viewer.
    private sealed record Yard(KnownObject Owner, Transform3D Place, CornerArea Area)
    {
        public List<(CellBatch Batch, int Slot)> Pieces { get; } = [];
        public (SceneryModel Model, float Brightness)? Mill { get; init; }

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

    private void RegisterDoor(KnownObject known, Transform3D place)
    {
        Ground?.Tracks.Register(known, place);
        if (known.Definition.Town.HasValue)
        {
            var gate = known.VisitPosition;
            var area = new CornerArea(gate.X, gate.Y, gate.X + 1, gate.Y + 1).Grow(EntrancePaths.Reach);
            _yards[known.Id] = new Yard(known, new Transform3D(place.Basis, MapSpace.ToGround(_context.State.Map, gate)), area);
        }
    }

    private void AddDressedArt(KnownObject known, IReadOnlyList<(SceneryModel Model, Transform3D Place, float Brightness)> dressed,
        List<(CellBatch Batch, int Slot)> cells)
    {
        if (SceneryModels.IsTussock(known))
        {
            cells.Add(Contact(known.Position, 0.98f));
        }

        if (dressed.Count > 0 && HamletYard.Supports(known.Definition.Id))
        {
            Ground?.Tracks.Register(known, dressed[0].Place);
            var mill = dressed.Count == 1 && known.Definition.Id is HamletYard.Wind or HamletYard.Brook;
            var at = known.Position;
            var area = new CornerArea(at.X, at.Y, at.X + known.Footprint.Width, at.Y + known.Footprint.Height).Grow(3);
            _yards[known.Id] = new Yard(known, dressed[0].Place, area)
            {
                Mill = mill ? (dressed[0].Model, dressed[0].Brightness) : null,
            };
            MarkYard(at);
            if (mill)
            {
                return;
            }
        }

        foreach (var (art, place, brightness) in dressed)
        {
            AddArt(art, SceneryFit.Seat(_context.State.Map, known, art, place), new Color(brightness, brightness, brightness), cells);
        }
    }

    private void RemoveYard(MapObjectId id)
    {
        Ground?.Tracks.Remove(id);
        if (_yards.Remove(id, out var yard))
        {
            yard.Clear();
        }
    }

    private void MarkYard(MapPosition tile)
    {
        if (tile.Level == _level && (Ground is not null || _yards.Count != 0))
        {
            var a = _yardChanges;
            _yardChanges = a.IsEmpty ? new CornerArea(tile.X, tile.Y, tile.X + 1, tile.Y + 1)
                : new CornerArea(Math.Min(tile.X, a.Left), Math.Min(tile.Y, a.Top), Math.Max(tile.X + 1, a.Right), Math.Max(tile.Y + 1, a.Bottom));
            QueueUpload();
        }
    }

    private void RefreshYards()
    {
        _yardChanges = CornerArea.Whole(_context.State.Map);
        QueueUpload();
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

        Ground?.Tracks.Connect(_context, _objectsAt, _yardChanges);
        foreach (var yard in _yards.Values)
        {
            if (!yard.Area.Overlaps(_yardChanges))
            {
                continue;
            }

            yard.Clear();
            if (yard.Owner.Definition.Town.HasValue && Ground?.Tracks.StraightExit(yard.Owner.Id) != true)
            {
                continue;
            }

            var layout = new HamletYard(_context, _objectsAt, yard.Owner, yard.Place);
            foreach (var part in layout.Draw())
            {
                var tile = MapSpace.ToMap(part.At, _level);
                var snow = _context.State.Map.Contains(tile) && SnowCover.Frozen(_context.State.Map.GetTerrain(tile));
                yard.Pieces.Add(Piece(part.Shape, part.Size, part.Basis, part.At, part.Colour, snow));
            }

            AddYardMotion(yard, layout);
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

    private readonly Dictionary<SceneryModel, SceneryModel> _workingMills = [];
    private Mesh? _linen;
    private Mesh? _race;

    // The static and working versions share the same source, scale and finish. Only an
    // explored millrace starts the waterwheel. Painting or hiding the river stops it.
    private SceneryModel WorkingMill(SceneryModel model, bool wind)
    {
        if (!_workingMills.TryGetValue(model, out var moving))
        {
            moving = new SceneryModel([.. model.Parts.Select(part =>
            {
                var bounds = part.Mesh.GetAabb();
                var mesh = Foliage.Swaying(part.Mesh, bounds.Position.Y, bounds.Size.Y, 0f, finish: model.Material, mill: wind ? 1 : 2);
                return (mesh, part.Place);
            })]);
            _workingMills[model] = moving;
        }

        return moving;
    }

    private void AddYardMotion(Yard yard, HamletYard layout)
    {
        if (yard.Mill is { } mill)
        {
            var wind = yard.Owner.Definition.Id == HamletYard.Wind;
            var art = wind || layout.Channel.Count > 0 ? WorkingMill(mill.Model, wind) : mill.Model;
            var light = mill.Brightness;
            AddArt(art, yard.Place, new Color(light, light, light), yard.Pieces);
        }

        foreach (var segment in layout.Channel)
        {
            _race ??= new BoxMesh
            {
                Size = new Vector3(0.24f, 0.075f, 0.39f),
                Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/millrace.gdshader") },
            };
            yard.Pieces.Add(Effect(_race, () => _race, segment.Origin).Add(segment, Colors.White));
        }

        if (layout.Chimney is { } top)
        {
            var smoke = Effect(SmokeLook, () => _smoke ??= LastingEffects.SmokeMesh(FogMask), top);
            yard.Pieces.Add(smoke.Add(new Transform3D(Basis.Identity, top), Colors.White));
        }

        if (layout.Line is { } line)
        {
            DryCloth(yard, line);
        }
    }

    private void DryCloth(Yard yard, Transform3D line)
    {
        _linen ??= new QuadMesh
        {
            Size = new Vector2(0.355f, 0.45f),
            CenterOffset = new Vector3(0, -0.212f, 0),
            SubdivideWidth = 9,
            SubdivideDepth = 6,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/yard_linen.gdshader") },
        };
        var cloth = Batch(_linen, () => _linen, line.Origin);
        var dyed = yard.Owner.Definition.Id == "scenery.hamlet.dyer-cottage";
        for (var i = -1; i <= 1; i++)
        {
            var length = i == 0 ? 1.09f : i < 0 ? 0.77f : 0.9f;
            var at = line * new Transform3D(Basis.FromScale(new Vector3(1, length, 1)), new Vector3(i * 0.423f, 0, 0));
            var tint = i == 0 ? "f2dbac" : i < 0 ? dyed ? "b54732" : "7893a9" : dyed ? "515085" : "c4a172";
            yard.Pieces.Add(cloth.Add(at, new Color(tint)));
        }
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
