using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    private readonly Dictionary<(Bedrock.Kind, bool), Mesh> _ledges = [];

    // The obstacle owns the ledges, including remembered scenery under fog (ADR-609).
    private void AddBedrock(KnownObject known, List<(CellBatch Batch, int Slot)> cells)
    {
        var id = known.Definition.Id;
        var mountain = id.StartsWith("scenery.mountain.", StringComparison.Ordinal);
        var butte = id.StartsWith("scenery.butte.", StringComparison.Ordinal);
        if (!mountain && !butte && !id.StartsWith("scenery.rock.", StringComparison.Ordinal) &&
            !id.StartsWith("scenery.tor.", StringComparison.Ordinal) && !id.StartsWith("scenery.outcrop.", StringComparison.Ordinal))
        {
            return;
        }

        var map = _context.State.Map;
        var width = known.Footprint.Width;
        var depth = known.Footprint.Height;
        foreach (var (dx, dy, cell) in known.Footprint.OccupiedCells)
        {
            var tile = known.Position.Offset(dx, dy);
            if (cell != FootprintCell.Blocked || !map.Contains(tile))
            {
                continue;
            }

            // The central cell of a turned arch still has a visible opening.
            if (id == "scenery.butte.rust-window" && dx == width / 2 && dy == depth / 2)
            {
                continue;
            }

            var terrain = map.GetTerrain(tile);
            var kind = terrain switch
            {
                TerrainType.Snow or TerrainType.Ice => Bedrock.Kind.Slate,
                TerrainType.Sand or TerrainType.Wasteland => Bedrock.Kind.Sandstone,
                TerrainType.Grass or TerrainType.ForestFloor => Bedrock.Kind.Moss,
                TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Rough => Bedrock.Kind.Granite,
                _ => Bedrock.Kind.None,
            };
            if (kind == Bedrock.Kind.None)
            {
                continue;
            }

            var ridge = mountain || butte;
            if (!_ledges.TryGetValue((kind, ridge), out var mesh))
            {
                _ledges[(kind, ridge)] = mesh = Bedrock.Make(kind, ridge);
            }

            var seed = RiverBed.Seed(tile.X, tile.Y);
            var size = 0.83f + ((seed & 255) * (0.25f / 255));
            var height = 0.62f + (((seed >> 8) & 255) * (0.68f / 255));
            var turn = ((seed >> 16) & 255) / 255f;
            var span = size;
            // Keep a common strike along an alpine ridge. Let its front row tumble down to the valley.
            if (mountain && kind == Bedrock.Kind.Slate)
            {
                height *= dy == depth - 1 ? 0.25f : 0.54f;
                span = 0.98f + ((seed >> 24) * (0.32f / 255));
                turn = (turn * 0.77f) + ((seed & 2) != 0 ? Mathf.Pi : 0);
            }
            else
            {
                height *= kind == Bedrock.Kind.Moss ? 0.13f : ridge ? 0.30f : 0.20f;
                turn *= Mathf.Tau;
            }

            var at = MapSpace.ToGround(map, tile);
            var footing = ridge ? Basis.Identity : MapSpace.OnSlope(map, tile);
            var basis = footing * new Basis(Vector3.Up, turn) * Basis.FromScale(new Vector3(span, height, size));
            cells.Add(Batch(mesh, () => mesh, at, fit: true).Add(new Transform3D(basis, at), Colors.White));
        }
    }
}
