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

    internal const string Brook = "scenery.hamlet.brook-mill";
    internal const string Wind = "scenery.hamlet.post-windmill";
    private readonly List<Part> _parts = [];
    private readonly AdventureMap _map = context.State.Map;
    private readonly Basis _axes = place.Basis.Orthonormalized();
    private readonly int _level = owner.Position.Level;
    internal List<Vector3> Grain { get; } = [];
    internal Vector3? Cart { get; private set; }
    internal Transform3D? Line { get; private set; }
    internal List<Transform3D> Channel { get; } = [];

    // The top centre of the chimney cap in each building's model coordinates.
    internal Vector3? Chimney => owner.Definition.Id switch
    {
        "scenery.hamlet.hearth-cottage" => place * new Vector3(-2.149f, 5.62f, -0.52f),
        "scenery.hamlet.alpine-home" => place * new Vector3(2.004f, 6.53f, -1.472f),
        "scenery.hamlet.reed-farmstead" => place * new Vector3(2.07f, 5.63f, -1.58f),
        "scenery.hamlet.dyer-cottage" => place * new Vector3(2.726f, 5.76f, -1.764f),
        _ => null,
    };

    public static bool Supports(string id) => id is Brook or Wind or "scenery.hamlet.hearth-cottage"
        or "scenery.hamlet.weaver-house" or "scenery.hamlet.woodcutter-lodge" or "scenery.hamlet.alpine-home"
        or "scenery.hamlet.clay-house" or "scenery.hamlet.dyer-cottage" or "scenery.hamlet.reed-farmstead";

    public List<Part> Draw()
    {
        if (owner.Definition.Town.HasValue)
        {
            GateRail(-.89f);
            GateRail(.89f);
            return _parts;
        }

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
                if (owner.Definition.Id is "scenery.hamlet.weaver-house" or "scenery.hamlet.dyer-cottage")
                {
                    DryingLine(edge + 0.25f, front + 0.32f);
                }

                break;
        }

        return _parts;
    }

    private Vector3 Point(float x, float z) => place.Origin + (_axes.X * x) + (_axes.Z * z);

    // Two short hitching rails near a busy gate. Leave a side open at a junction or on uneven ground.
    private void GateRail(float x)
    {
        const float front = 1.15f;
        var low = float.MaxValue;
        var high = float.MinValue;
        for (var i = -2; i <= 2; i++)
        {
            var z = front + (i * .24f);
            var tile = Tile(x, z);
            if (!Free(tile) || tiles.At(tile).HasValue)
            {
                return;
            }

            var p = Point(x, z);
            var height = MapSpace.GroundY(_map, _level, p.X, p.Z);
            low = Math.Min(low, height);
            high = Math.Max(high, height);
        }

        if (high - low > .11f)
        {
            return;
        }

        for (var i = -1; i <= 1; i++)
        {
            var z = front + (i * .45f);
            Add(ModelShape.Box, x, z, .127f, new(.083f, .35f, .083f), "66422c");
            Add(ModelShape.Box, x, z, .289f, new(.098f, .041f, .098f), "a67a4d");
        }

        Add(ModelShape.Box, x, front, .19f, new(.063f, .072f, 1.02f), "ab7846");
        Add(ModelShape.Box, x, front, .082f, new(.056f, .045f, .98f), "865635");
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

    // Keep the entire rack on open ground. A level crossbar joins two posts set at their own ground heights.
    private void DryingLine(float x, float z)
    {
        var low = float.MaxValue;
        var high = float.MinValue;
        for (var i = -3; i <= 3; i++)
        {
            var a = x + (i * 0.22f);
            if (!Free(Tile(a, z)) || !Free(Tile(a, z + 0.14f)))
            {
                return;
            }

            var foot = Point(a, z);
            var height = MapSpace.GroundY(_map, _level, foot.X, foot.Z);
            low = Math.Min(low, height);
            high = Math.Max(high, height);
        }

        if (high - low > 0.24f)
        {
            return;
        }

        var top = high + 0.69f;
        for (var i = -1; i <= 1; i += 2)
        {
            var a = x + (i * 0.66f);
            var foot = Point(a, z);
            var h = top - MapSpace.GroundY(_map, _level, foot.X, foot.Z);
            Add(ModelShape.Box, a, z, h / 2, new(0.048f, h + 0.12f, 0.048f), "714124");
        }

        var centre = Point(x, z);
        centre.Y = top;
        var basis = new Basis(Vector3.Up, Mathf.Atan2(_axes.Z.X, _axes.Z.Z));
        _parts.Add(new Part(ModelShape.Box, new(1.41f, 0.031f, 0.035f), basis, centre, new Color("ad8051")));
        Line = new Transform3D(basis, centre);
    }

    private bool OpenBank(MapPosition tile) =>
        _map.Contains(tile) && context.IsExplored(tile) && _map.GetRiver(tile) is RiverType.Clear or RiverType.Muddy
        && _map.GetRoad(tile) == RoadType.None && tiles.At(tile) is null;

    private void Millrace()
    {
        // Only connect a wheel with an explored fresh-water bank on its own side.
        var bank = Tile(2.35f, 0);
        if (!context.Shows(MapLayer.Rivers) || !OpenBank(bank) || !Free(Tile(1.63f, 0)))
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
                // A mill centred between two rows can meet both river tiles at the mouth.
                if (!Free(tile) && tile != bank && !(i >= 3 && OpenBank(tile)))
                {
                    return;
                }
            }
        }

        for (var i = 0; i < 5; i++)
        {
            var x = 1.31f + (i * 0.22f);
            var drop = i * i * 0.0045f;
            var p = Point(x, 0);
            p.Y = MapSpace.GroundY(_map, _level, p.X, p.Z) + 0.043f - drop;
            Channel.Add(new Transform3D(_axes, p));
            foreach (var side in new[] { -0.25f, 0.25f })
            {
                Add(ModelShape.Box, x, side, 0.06f - drop, new(0.214f, 0.21f, 0.145f), i % 2 == 0 ? "a6987b" : "c4b79e");
            }
        }
    }
}
