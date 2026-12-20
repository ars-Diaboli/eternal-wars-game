using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The map editor's start zones (MP-4, ADR-197): a thin plate of the player's colour on every tile of a start zone, on the shown level. The game
/// never adds this view. Redrawn when zones are painted or the level changes; a change of the ground lays again only the plates on the tiles it
/// reaches.
/// </summary>
public partial class StartZonesView : Node3D
{
    private MapViewContext _context = null!;
    private readonly List<MultiMeshInstance3D> _plates = [];

    /// <summary>Each plate's drawing square and slot, by tile.</summary>
    private readonly Dictionary<MapPosition, (MultiMesh Batch, int Slot)> _plateOf = [];

    /// <summary>
    /// Each tile's plate as last laid, on any level: a redraw lays again only the tiles without one, a change of the ground forgets those it
    /// reaches (ADR-533).
    /// </summary>
    private readonly System.Collections.Concurrent.ConcurrentDictionary<MapPosition, Transform3D> _laid = new();

    public void Bind(MapViewContext context)
    {
        _context = context;
        this.WhileInTree(
            () =>
            {
                context.LevelChanged += Rebuild;
                context.HiddenChanged += ShowLayer;
            },
            () =>
            {
                context.LevelChanged -= Rebuild;
                context.HiddenChanged -= ShowLayer;
            });
        ShowLayer();
        this.SubscribeWhileInTree<StartZonesPainted>(context.Events, _ => Rebuild());
        this.SubscribeWhileInTree<TerrainPainted>(context.Events, e =>
        {
            foreach (var level in e.Positions.GroupBy(p => p.Level))
            {
                Forget(level.Key, ReliefSurface.ReachOfPaint(level)); // rock lays no plate, and the shown ground moves round painted tiles
            }
        });
        this.SubscribeWhileInTree<GroundHeightsChanged>(context.Events, e =>
        {
            Forget(e.Level, ReliefSurface.Reach(e.Area));
            if (e.Level == _context.Level)
            {
                Relay(ReliefSurface.Reach(e.Area));
            }
        });
        Rebuild();
    }

    /// <summary>The editor's layers (ADR-262): the view hides with its kind.</summary>
    private void ShowLayer() => Visible = _context.Shows(MapLayer.StartZones);

    private void Rebuild()
    {
        if (_context is null)
        {
            return;
        }

        foreach (var plates in _plates)
        {
            plates.QueueFree();
        }

        _plates.Clear();
        _plateOf.Clear();
        var map = _context.State.Map;
        // A single map-wide batch submits every start zone even when none is on screen.
        // Keep the plate order within each square, sharing the same box and material.
        const int side = MapObjectsView.RegionTiles;
        var squares = map.Positions(_context.Level).Where(p => map.GetStartZone(p) is not null)
            .GroupBy(p => (p.X / side, p.Y / side)).Select(g => g.ToArray()).ToArray();
        if (squares.Length == 0)
        {
            return;
        }

        var mesh = new BoxMesh
        {
            Size = new Vector3(0.96f, 0.02f, 0.96f),
            Material = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        };
        // The plates worked out side by side on the thread pool (they read the map and the ground only), written into one array (a
        // transform's 12 floats, row by row with the origin last in each, then the colour's 4) and sent once per square (ADR-533).
        var tiles = squares.SelectMany(square => square).ToArray();
        var buffer = new float[tiles.Length * 16];
        Parallel.For(0, tiles.Length, i =>
        {
            var tile = tiles[i];
            var plate = _laid.GetOrAdd(tile, Plate);
            var (basis, origin) = (plate.Basis, plate.Origin);
            var colour = Palette.ForSlot(map.GetStartZone(tile)!.Value) with { A = 0.35f };
            var at = buffer.AsSpan(i * 16, 16);
            (at[0], at[1], at[2], at[3]) = (basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X);
            (at[4], at[5], at[6], at[7]) = (basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y);
            (at[8], at[9], at[10], at[11]) = (basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z);
            (at[12], at[13], at[14], at[15]) = (colour.R, colour.G, colour.B, colour.A);
        });
        var first = 0;
        foreach (var square in squares)
        {
            var multi = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = mesh,
                InstanceCount = square.Length,
            };
            for (var i = 0; i < square.Length; i++)
            {
                _plateOf[square[i]] = (multi, i);
            }

            RenderingServer.MultimeshSetBuffer(multi.GetRid(), buffer.AsSpan(first * 16, square.Length * 16));
            first += square.Length;
            var plates = new MultiMeshInstance3D { Multimesh = multi };
            _plates.Add(plates);
            AddChild(plates);
        }
    }

    /// <summary>Lays again the plates on the tiles with a corner in <paramref name="area"/> (they lie on their tile's slope).</summary>
    private void Relay(CornerArea area)
    {
        if (_plates.Count == 0 || area.IsEmpty)
        {
            return;
        }

        var map = _context.State.Map;
        for (var y = Math.Max(area.Top - 1, 0); y <= Math.Min(area.Bottom, map.Height - 1); y++)
        {
            for (var x = Math.Max(area.Left - 1, 0); x <= Math.Min(area.Right, map.Width - 1); x++)
            {
                var tile = new MapPosition(x, y, _context.Level);
                if (_plateOf.TryGetValue(tile, out var plate))
                {
                    plate.Batch.SetInstanceTransform(plate.Slot, _laid.GetOrAdd(tile, Plate));
                }
            }
        }
    }

    /// <summary>The plates laid on the tiles of <paramref name="level"/> with a corner in <paramref name="area"/> forgotten.</summary>
    private void Forget(int level, CornerArea area)
    {
        for (var y = area.Top - 1; y <= area.Bottom; y++)
        {
            for (var x = area.Left - 1; x <= area.Right; x++)
            {
                _laid.TryRemove(new MapPosition(x, y, level), out _);
            }
        }
    }

    /// <summary>A tile's plate on its slope; none on rock, whose cliff a flat plate cannot lie on (ADR-478).</summary>
    private Transform3D Plate(MapPosition tile)
    {
        var map = _context.State.Map;
        if (map.GetTerrain(tile) == TerrainType.Rock)
        {
            return new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), MapSpace.ToGround(map, tile));
        }

        var normal = MapSpace.GroundNormal(map, tile); // the slope's, worked out once for the turn and the lift
        return new Transform3D(new Basis(new Quaternion(Vector3.Up, normal)), MapSpace.ToGround(map, tile) + (normal * 0.03f));
    }
}
