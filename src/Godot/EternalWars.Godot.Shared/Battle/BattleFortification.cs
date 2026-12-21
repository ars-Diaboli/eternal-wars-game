using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One target and shudder pivot per supplied rectangle. Only this target's batches change on damage.</summary>
internal partial class BattleFortification : Node3D
{
    private string? _town;
    private SiegeLook _look = SiegeLook.Default;
    private Color Stone => _town == TownIds.Haven ? new("dbccb1") : _look.Stone;
    private Color Cap => _town switch
    {
        TownIds.Haven => new("fff0cc"),
        TownIds.Inferno => new("ae4930"),
        TownIds.Dungeon => new("bfb4cf"),
        TownIds.Necropolis => new("988e88"),
        TownIds.SwampBestiary => new("d5bd85"),
        _ => Stone.Lightened(0.27f),
    };
    private Color Slate => _town switch
    {
        TownIds.Haven => new("344878"),
        TownIds.Academy => new("3b928d"),
        TownIds.Conflux => new("428b83"),
        _ => _look.Roof,
    };
    private Color Shade => Stone.Darkened(0.53f);
    private Color Gold => _town switch
    {
        TownIds.Necropolis => new("a6f6ef"),
        TownIds.Sylvan => new("ffd880"),
        TownIds.Conflux => new("b884ff"),
        TownIds.Dungeon => new("dc90ff"),
        TownIds.Inferno => new("ff791b"),
        TownIds.Stronghold or TownIds.DragonUtopia => new("ecd9a3"),
        _ => new("ffc457"),
    };
    private Color Oak => _town == TownIds.Haven ? new("93512a") : _look.Gate;
    // The shapes never hold faction colour or damage state. Each target owns only its instance buffers.
    private static readonly SphereMesh _dome = new() { Radius = 0.5f, Height = 1, RadialSegments = 8, Rings = 4 };
    private static readonly CylinderMesh _pyramid = new() { Height = 1, RadialSegments = 4, Rings = 0, TopRadius = 0 };
    private static readonly BoxMesh _box = new();
    private static readonly CylinderMesh _round = new() { Height = 1, RadialSegments = 12, Rings = 0 };
    private static readonly CylinderMesh _spire = new() { Height = 1, RadialSegments = 12, Rings = 0, TopRadius = 0 };
    private readonly Dictionary<Mesh, List<(Transform3D Place, Color Tint)>> _parts = [];
    private SiegeStructureInfo _info = null!;
    private Material _material = null!;
    private int _level;
    private int _state = -1;
    internal bool IsBreach => _state == 0;

    public void Bind(SiegeStructureInfo info, SiegeLayout layout, Material material)
    {
        _info = info;
        _material = material;
        _level = layout.FortLevel;
        _town = layout.Town?.Value;
        _look = SiegeLook.Of(layout.Town);
        Name = $"{info.Kind}_{info.Structure}";
        Position = BattleSpace.Center(info.Rect);
        ShowHealth(info.Health);
    }

    public void ShowHealth(int health)
    {
        var full = _info.Kind switch
        {
            SiegeStructureKind.Wall => SiegeRules.WallHealth(_level),
            SiegeStructureKind.Gate => SiegeRules.GateHealth(_level),
            _ => SiegeRules.TowerHealth,
        };
        var state = health == 0 ? 0 : health < full ? 1 : 2;
        if (_state == state)
        {
            return;
        }

        _state = state;
        foreach (var child in GetChildren())
        {
            if (child is MultiMeshInstance3D group) Release(group);
            RemoveChild(child);
            child.QueueFree();
        }

        var depth = _info.Rect.Height * BattleSpace.CellSize;
        if (state == 0)
        {
            // Leave both the pick plane and the passage clear through the middle.
            for (var i = 0; i < 12; i++)
            {
                var size = 0.06f + (i % 3 * 0.04f);
                Part(_box, i % 3 == 0 ? Shade : Stone, ((i % 4) - 1.5f) * 0.10f, size * 0.3f,
                    (i % 2 == 0 ? 1 : -1) * ((depth * 0.5f) - 0.08f - (i / 4 * 0.10f)), size, size, size, i * 0.73f);
            }
        }
        else if (_info.Kind == SiegeStructureKind.Wall)
        {
            Wall(depth, state == 1);
        }
        else if (_info.Kind == SiegeStructureKind.Gate)
        {
            Gate(depth, state == 1);
        }
        else
        {
            var keep = _info.Kind == SiegeStructureKind.Keep;
            Tower(0, keep ? 1.02f : 0.72f, keep ? 1.54f : 1.16f, state == 1);
            if (keep)
            {
                Tower(-0.65f, 0.54f, 0.95f, false);
                Tower(0.65f, 0.54f, 0.95f, false);
            }
        }

        foreach (var (mesh, items) in _parts)
        {
            var batch = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = mesh,
                InstanceCount = items.Count,
            };
            for (var i = 0; i < items.Count; i++)
            {
                batch.SetInstanceTransform(i, items[i].Place);
                batch.SetInstanceColor(i, items[i].Tint.SrgbToLinear());
            }

            AddChild(new MultiMeshInstance3D { Multimesh = batch, MaterialOverride = _material });
        }

        _parts.Clear();
    }

    public override void _ExitTree()
    {
        foreach (var group in GetChildren().OfType<MultiMeshInstance3D>()) Release(group);
    }

    private static void Release(MultiMeshInstance3D group)
    {
        var buffer = group.Multimesh;
        group.Multimesh = null;
        buffer.Dispose();
    }

    private void Wall(float depth, bool damaged)
    {
        var h = _level == 3 ? 0.80f : 0.67f;
        if (_town == TownIds.Stronghold)
        {
            Palisade(depth, h, damaged);
            return;
        }

        Part(_box, Shade, 0, 0.10f, 0, 0.49f, 0.20f, depth);
        Part(_box, damaged ? Shade : Stone, 0, h / 2, 0, 0.40f, h, depth - 0.025f);
        Part(_box, Cap, 0, h, 0, 0.48f, 0.10f, depth - 0.02f);
        Part(_box, damaged ? Shade : Oak, 0, h + 0.056f, 0, 0.25f, 0.02f, depth - 0.04f);
        foreach (var side in new[] { -1, 1 })
        {
            Part(_box, Stone, 0, h / 2, side * ((depth / 2) - 0.09f), 0.48f, h + 0.16f, 0.15f);
            for (var i = -4; i <= 4; i++)
            {
                if (!damaged || Math.Abs(i) > 2)
                {
                    Merlon(side, i, h, i * depth / 10);
                }
            }
        }
    }

    private void Palisade(float depth, float h, bool damaged)
    {
        var pitch = depth / 12;
        for (var i = 0; i < 12; i++)
        {
            var z = ((i + 0.5f) * pitch) - (depth / 2);
            var height = damaged && i is >= 4 and <= 7 ? h / 2 : h + (i % 3 * 0.045f);
            Part(_round, i % 2 == 0 ? Stone : Oak, 0, height / 2, z, 0.33f, height, pitch);
            Part(_spire, Cap, 0, height + 0.10f, z, 0.33f, 0.20f, pitch);
        }

        foreach (var side in new[] { -1, 1 })
        {
            Part(_box, Shade, side * 0.16f, h * 0.4f, 0, 0.07f, 0.105f, depth);
            if (!damaged)
            {
                Part(_box, Oak, side * 0.16f, h * 0.85f, 0, 0.07f, 0.105f, depth);
            }
        }
    }

    private void Merlon(int side, int i, float h, float z)
    {
        switch (_town)
        {
            case TownIds.Inferno:
            case TownIds.Necropolis:
                var height = i % 2 == 0 ? 0.31f : 0.18f;
                Part(_pyramid, i % 2 == 0 ? Cap : Slate, side * 0.15f, h + (height / 2), z, 0.18f, height, 0.24f, Mathf.Pi / 4);
                break;
            case TownIds.Sylvan:
                Part(_spire, i % 2 == 0 ? Slate : Stone, side * 0.14f, h + 0.15f, z, 0.25f, 0.32f, 0.32f);
                break;
            case TownIds.SwampBestiary:
                Part(_dome, Cap, side * 0.15f, h + 0.05f, z, 0.19f, 0.27f, 0.25f);
                break;
            case TownIds.Dungeon:
            case TownIds.DragonUtopia:
                Part(_box, i % 3 == 0 ? Slate : Cap, side * 0.16f, h + 0.12f, z, 0.15f, 0.18f, 0.15f, Mathf.Pi / 4);
                break;
            default:
                Part(_box, Cap, side * 0.18f, h + 0.125f, z, 0.115f, 0.16f, 0.14f);
                break;
        }
    }

    private void Gate(float depth, bool damaged)
    {
        for (var i = 0; i < 12; i++)
        {
            var z = (((i + 0.5f) / 12) - 0.5f) * depth;
            var h = damaged && i is 4 or 5 or 7 ? 0.40f : 0.80f;
            Part(_box, i % 2 == 0 ? Oak : Oak.Darkened(0.12f), 0, h / 2, z, 0.28f, h, depth * 0.081f);
        }

        foreach (var sign in new[] { -1, 1 })
        {
            Tower(sign * ((depth / 2) - 0.23f), 0.47f, 1.04f, false);
            Part(_box, Shade, 0, 0.24f, sign * 0.38f, 0.33f, 0.09f, 0.72f);
            if (!damaged)
            {
                Part(_box, Gold, 0, 0.82f, sign * 0.38f, 0.38f, 0.06f, 0.71f);
            }
        }

        if (!damaged)
        {
            Part(_box, Slate, 0, 0.89f, 0, 0.47f, 0.08f, 0.63f);
            Crest();
        }
    }

    private void Crest()
    {
        if (_town == TownIds.Haven)
        {
            Part(_round, Gold, 0, 0.95f, 0, 0.32f, 0.06f, 0.32f);
            for (var i = 0; i < 4; i++)
            {
                Part(_box, Gold, 0, 0.95f, 0, 0.05f, 0.04f, 0.48f, i * Mathf.Pi / 4);
            }
        }
        else if (_town is TownIds.Stronghold or TownIds.SwampBestiary or TownIds.DragonUtopia)
        {
            foreach (var sign in new[] { -1, 1 })
            {
                Part(_spire, Gold, 0, 1.10f, sign * 0.19f, 0.17f, 0.43f, 0.17f, lean: sign * 0.39f);
            }
        }
        else
        {
            Part(_pyramid, Gold, 0, 1.07f, 0, 0.39f, 0.31f, 0.51f);
        }
    }

    private void Tower(float z, float d, float h, bool damaged)
    {
        Part(_round, damaged ? Shade : Stone, 0, h / 2, z, d, h, d);
        Part(_round, Shade, 0, 0.10f, z, d * 1.1f, 0.20f, d * 1.1f);
        Part(_round, Cap, 0, h * 0.68f, z, d * 1.06f, 0.065f, d * 1.06f);
        Part(_round, Cap, 0, h, z, d * 1.12f, 0.13f, d * 1.12f);
        for (var i = 0; i < 6; i++)
        {
            var turn = (i + 0.5f) * Mathf.Pi / 3;
            Part(_box, Shade, Mathf.Sin(turn) * d * 0.48f, h * 0.84f, z + (Mathf.Cos(turn) * d * 0.48f),
                d * 0.12f, 0.18f, 0.045f, turn);
        }

        if (!damaged)
        {
            Roof(z, d, h);
        }
    }

    private void Roof(float z, float d, float h)
    {
        var y = h + 0.11f;
        Part(_round, Slate.Darkened(0.3f), 0, y, z, d * 1.21f, 0.07f, d * 1.21f);
        switch (_look.Roofs)
        {
            case RoofShape.Spikes:
                // The furnace has a hollow crown. The necropolis has a taller central needle.
                var inferno = _town == TownIds.Inferno;
                Part(_round, inferno ? Gold : Shade, 0, y + 0.044f, z, d * 0.72f, 0.05f, d * 0.72f);
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.Pi / 3;
                    var spike = d * (inferno ? 0.89f : 0.49f);
                    Part(_spire, i % 2 == 0 ? Stone : Slate, Mathf.Sin(angle) * d * 0.42f, y + (spike / 2),
                        z + (Mathf.Cos(angle) * d * 0.42f), d * 0.30f, spike, d * 0.30f, angle, inferno ? 0.27f : 0);
                }

                if (!inferno)
                {
                    Part(_spire, Slate, 0, y + (d * 0.56f), z, d * 0.75f, d * 1.12f, d * 0.75f);
                    Part(_spire, Gold, 0, y + d, z, d * 0.17f, d * 0.34f, d * 0.17f);
                }

                break;
            case RoofShape.Dome:
                Part(_dome, Slate, 0, y + (d * 0.12f), z, d * 1.13f, d * 0.92f, d * 1.13f);
                Part(_round, Gold, 0, y + (d * 0.20f), z, d * 1.14f, 0.045f, d * 1.14f);
                Part(_spire, Gold, 0, y + (d * 0.64f), z, d * 0.22f, d * 0.49f, d * 0.22f);
                break;
            case RoofShape.Pyramid:
                Part(_pyramid, Slate, 0, y + (d * 0.44f), z, d * 1.48f, d * 0.88f, d * 1.48f, Mathf.Pi / 4);
                Part(_pyramid, Gold, 0, y + (d * 0.94f), z, d * 0.38f, d * 0.6f, d * 0.38f);
                break;
            case RoofShape.Battlements:
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * Mathf.Pi / 4;
                    Part(_box, Cap, Mathf.Sin(angle) * d * 0.47f, y + 0.10f, z + (Mathf.Cos(angle) * d * 0.47f),
                        d * 0.19f, 0.22f, d * 0.20f, angle);
                }

                break;
            default:
                var height = _town == TownIds.SwampBestiary ? d * 0.58f : d * 1.04f;
                Part(_spire, Slate, 0, y + (height / 2), z, d * 1.22f, height, d * 1.22f);
                if (_town == TownIds.Sylvan)
                {
                    Part(_spire, Slate.Lightened(0.14f), 0, y + (height * 0.81f), z, d * 0.9f, height * 0.76f, d * 0.9f);
                }

                Part(_spire, Gold, 0, y + height, z, d * 0.19f, d * 0.36f, d * 0.19f);
                break;
        }
    }

    private void Part(Mesh mesh, Color tint, float x, float y, float z, float width, float height, float depth, float turn = 0, float lean = 0)
    {
        if (!_parts.TryGetValue(mesh, out var parts))
        {
            _parts[mesh] = parts = [];
        }

        var basis = new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, lean) * Basis.FromScale(new Vector3(width, height, depth));
        parts.Add((new Transform3D(basis, new Vector3(x, y, z)), tint));
    }
}
