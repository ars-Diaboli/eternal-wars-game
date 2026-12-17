using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Small props at the feet of the catalog buildings. Work in the placed model's facing,
/// including its slight turn and mirror. Sample every foot separately on the relief (ADR-605).</summary>
internal sealed class HamletYard(MapViewContext context, DrawnObjectTiles tiles, KnownObject owner, Transform3D place)
{
    internal readonly record struct Part(ModelShape Shape, Vector3 Size, Basis Basis, Vector3 At, Color Colour);

    private const string Brook = "scenery.hamlet.brook-mill";
    private const string Wind = "scenery.hamlet.post-windmill";
    private readonly List<Part> _parts = [];
    private readonly AdventureMap _map = context.State.Map;
    private readonly Basis _axes = place.Basis.Orthonormalized();
    private readonly int _level = owner.Position.Level;
    internal List<Vector3> Grain { get; } = [];
    internal Vector3? Cart { get; private set; }

    public static bool Supports(string id) => id is Brook or Wind or "scenery.hamlet.hearth-cottage"
        or "scenery.hamlet.weaver-house" or "scenery.hamlet.woodcutter-lodge" or "scenery.hamlet.alpine-home"
        or "scenery.hamlet.clay-house" or "scenery.hamlet.dyer-cottage" or "scenery.hamlet.reed-farmstead";

    public List<Part> Draw()
    {
        switch (owner.Definition.Id)
        {
            case Brook:
                Barrel(0.52f, 1.03f);
                Barrel(0.86f, 0.96f);
                Millrace();
                break;
            case Wind:
                Plot(-2.04f, -0.18f, grain: true);
                Barrel(-1.32f, 1.12f);
                Sacks(-0.88f, 1.28f);
                if (Free(Tile(-1.46f, -0.93f)) && Free(Tile(-1.46f, -1.42f)))
                {
                    var p = Point(-1.46f, -1.16f);
                    p.Y = MapSpace.GroundY(_map, _level, p.X, p.Z);
                    Cart = p;
                }
                break;
            default:
                var edge = owner.Definition.Footprint.Width * 0.5f;
                var front = owner.Definition.Footprint.Height * 0.5f;
                Plot(-edge - 0.35f, 0.21f, grain: false);
                Logs(edge - 0.46f, front + 0.02f);
                break;
        }

        return _parts;
    }

    private Vector3 Point(float x, float z) => place.Origin + (_axes.X * x) + (_axes.Z * z);

    // A trace of wear to a nearby road. It does not extend the road network or cross a ford.
    public (Vector2 From, Vector2 To)? Approach()
    {
        if (!context.Shows(MapLayer.Roads))
        {
            return null;
        }

        var door = Point(0, (owner.Definition.Footprint.Height * 0.5f) - 0.18f);
        var start = new Vector2(door.X, door.Z);
        var centre = new MapPosition(Mathf.RoundToInt(start.X), Mathf.RoundToInt(start.Y), _level);
        var best = 3.25f;
        (Vector2, Vector2)? choice = null;
        for (var y = -3; y <= 3; y++)
        {
            for (var x = -3; x <= 3; x++)
            {
                var tile = centre.Offset(x, y);
                var end = new Vector2(tile.X, tile.Y);
                var distance = start.DistanceTo(end);
                if (distance < 0.35f || distance >= best || (end - start).Dot(new Vector2(_axes.Z.X, _axes.Z.Z)) < 0.2f
                    || !_map.Contains(tile) || !context.IsExplored(tile) || _map.GetRoad(tile) == RoadType.None || !Clear(start, end))
                {
                    continue;
                }

                choice = (start, end);
                best = distance;
            }
        }

        return choice;
    }

    private bool Clear(Vector2 start, Vector2 end)
    {
        for (var i = 0; i <= 16; i++)
        {
            var p = start.Lerp(end, i / 16f);
            if (!Available(new MapPosition(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Y), _level)))
            {
                return false;
            }
        }

        return true;
    }

    private MapPosition Tile(float x, float z)
    {
        var p = Point(x, z);
        return new MapPosition(Mathf.RoundToInt(p.X), Mathf.RoundToInt(p.Z), _level);
    }

    private bool Free(MapPosition tile) => Available(tile) && _map.GetRoad(tile) == RoadType.None;

    private bool Available(MapPosition tile) =>
        _map.Contains(tile) && context.IsExplored(tile) && (tiles.At(tile) is not { } id || id == owner.Id)
        && _map.GetTerrain(tile) is not (TerrainType.Water or TerrainType.ShallowWater or TerrainType.Rock)
        && _map.GetRiver(tile) == RiverType.None;

    private void Add(ModelShape shape, float x, float z, float rise, Vector3 size, string colour, float roll = 0)
    {
        var p = Point(x, z);
        p.Y = MapSpace.GroundY(_map, _level, p.X, p.Z) + rise;
        // Symmetric pieces need the mirrored position only. Keep the basis right-handed for face culling.
        var turn = new Basis(Vector3.Up, Mathf.Atan2(_axes.Z.X, _axes.Z.Z));
        _parts.Add(new Part(shape, size, turn * new Basis(Vector3.Back, roll), p, new Color(colour)));
    }

    private void Barrel(float x, float z)
    {
        if (!Free(Tile(x, z)))
        {
            return;
        }

        Add(ModelShape.Cylinder, x, z, 0.16f, new(0.145f, 0.38f, 0), "98623a");
        foreach (var y in new[] { 0.065f, 0.29f })
        {
            Add(ModelShape.Cylinder, x, z, y, new(0.156f, 0.036f, 0), "413936");
        }

        Add(ModelShape.Cylinder, x, z, 0.355f, new(0.12f, 0.016f, 0), "bc8c55");
    }

    private void Sacks(float x, float z)
    {
        for (var i = 0; i < 2; i++)
        {
            var a = x + (i * 0.28f);
            if (Free(Tile(a, z)))
            {
                Add(ModelShape.Sphere, a, z, 0.13f, new(0.16f, 0.22f, 0), i == 0 ? "ceac74" : "b29160");
                Add(ModelShape.Cone, a, z, 0.36f, new(0.057f, 0.094f, 0), "846136");
            }
        }
    }

    private void Logs(float x, float z)
    {
        if (!Free(Tile(x - 0.34f, z)) || !Free(Tile(x + 0.34f, z)))
        {
            return;
        }

        for (var i = 0; i < 5; i++)
        {
            var y = i < 3 ? 0.046f : 0.167f;
            var at = z + (i < 3 ? i - 1 : i - 3.5f) * 0.134f;
            Add(ModelShape.Cylinder, x, at, y, new(0.075f, 0.67f, 0), "70432b", Mathf.Pi / 2);
            Add(ModelShape.Cylinder, x, at, y, new(0.054f, 0.683f, 0), "c69960", Mathf.Pi / 2);
        }
    }

    private void Plot(float x, float z, bool grain)
    {
        var width = grain ? 1.02f : 0.76f;
        for (var i = -1; i <= 1; i++)
        {
            for (var j = -1; j <= 1; j++)
            {
                var tile = Tile(x + (i * width / 2), z + (j * 0.49f));
                if (!Free(tile) || _map.GetTerrain(tile) is not (TerrainType.Dirt or TerrainType.Grass or TerrainType.Highlands))
                {
                    return;
                }
            }
        }

        for (var row = -1; row <= 1; row++)
        {
            var a = x + (row * 0.24f);
            for (var j = 0; j < 5; j++)
            {
                var b = z - 0.35f + (j * 0.174f);
                Add(ModelShape.Box, a, b, -0.035f, new(0.236f, 0.107f, 0.18f), "664125");
                if (!grain)
                {
                    Add(ModelShape.Sphere, a, b, 0.079f, new(0.098f, 0.083f, 0), j % 2 == 0 ? "83a63b" : "577b27");
                }
                else if (j % 2 == 0)
                {
                    var p = Point(a, b);
                    p.Y = MapSpace.GroundY(_map, _level, p.X, p.Z);
                    Grain.Add(p);
                }
            }
        }

        var rail = x - (width / 2);
        for (var j = -1; j <= 1; j++)
        {
            Add(ModelShape.Box, rail, z + (j * 0.46f), 0.103f, new(0.057f, 0.32f, 0.057f), "694227");
        }

        Add(ModelShape.Box, rail, z, 0.16f, new(0.049f, 0.063f, 0.98f), "a17348");
    }

    private void Millrace()
    {
        // Only connect a wheel with an explored fresh-water bank on its own side.
        var bank = Tile(2.35f, 0);
        if (!context.Shows(MapLayer.Rivers) || !_map.Contains(bank) || !context.IsExplored(bank)
            || _map.GetRiver(bank) is not (RiverType.Clear or RiverType.Muddy)
            || _map.GetRoad(bank) != RoadType.None || tiles.At(bank) is not null || !Free(Tile(1.63f, 0)))
        {
            return;
        }

        // Check the whole channel before placing any stone. A blocked bank must not leave a stub.
        for (var i = 0; i < 5; i++)
        {
            var x = 1.31f + (i * 0.22f);
            for (var side = -1; side <= 1; side++)
            {
                var tile = Tile(x, side * 0.25f);
                if (tile != bank && !Free(tile))
                {
                    return;
                }
            }
        }

        for (var i = 0; i < 5; i++)
        {
            var x = 1.31f + (i * 0.22f);
            var drop = i * i * 0.0045f;
            Add(ModelShape.Box, x, 0, 0.012f - drop, new(0.25f, 0.05f, 0.39f), "7db6bd");
            Add(ModelShape.Sphere, x, 0.1f * Mathf.Cos(i * 3f), 0.04f - drop, new(0.077f, 0.019f, 0), "c3e6e5");
            foreach (var side in new[] { -0.25f, 0.25f })
            {
                Add(ModelShape.Box, x, side, 0.06f - drop, new(0.214f, 0.21f, 0.145f), i % 2 == 0 ? "a6987b" : "c4b79e");
            }
        }
    }
}
