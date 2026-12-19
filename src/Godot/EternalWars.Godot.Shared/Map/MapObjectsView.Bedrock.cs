using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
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
                TerrainType.Lava or TerrainType.Subterranean when mountain => Bedrock.Kind.Basalt,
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

            var at = MapSpace.ToGround(map, tile);
            Basis basis;
            if (ridge)
            {
                var shelf = Foothill.At(map, known.Position, known.Footprint, dx, dy, mountain);
                var face = new Basis(Vector3.Up, shelf.Turn);
                basis = face * Basis.FromScale(new Vector3(shelf.Across, shelf.Height, shelf.Depth));
                if (shelf.Shrub is { } shrub && _scenery.FindArt(shrub) is { } bush)
                {
                    if (SnowCover.Frozen(terrain))
                    {
                        bush = _scenery.SnowCovered(bush);
                    }

                    // Set the roots in the gap between the last two broken shelves.
                    var root = at + (face * new Vector3(-0.15f, 0, 0.39f));
                    var scale = SceneryModels.BaseScale(shrub, bush.Bounds, 1) * 0.66f;
                    root.Y = MapSpace.GroundY(map, tile.Level, root.X, root.Z) - (bush.Bounds.Position.Y * scale) - 0.035f;
                    AddArt(bush, new Transform3D(face.Scaled(Vector3.One * scale), root), Colors.White, cells);
                }
            }
            else
            {
                var seed = RiverBed.Seed(tile.X, tile.Y);
                var size = 0.83f + ((seed & 255) * (0.25f / 255));
                var height = (0.62f + (((seed >> 8) & 255) * (0.68f / 255))) * (kind == Bedrock.Kind.Moss ? 0.13f : 0.20f);
                var turn = ((seed >> 16) & 255) / 255f * Mathf.Tau;
                basis = MapSpace.OnSlope(map, tile) * new Basis(Vector3.Up, turn) * Basis.FromScale(new Vector3(size, height, size));
            }

            cells.Add(Batch(mesh, () => mesh, at, fitTiles: RegionTiles).Add(new Transform3D(basis, at), Colors.White));
        }
    }
}
