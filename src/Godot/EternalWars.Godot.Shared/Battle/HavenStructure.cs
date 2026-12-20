using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>One target and shudder pivot per supplied rectangle. Only this target's batches change on damage.</summary>
internal partial class HavenStructure : Node3D
{
    private static readonly Color Stone = new("dbccb1");
    private static readonly Color Cap = new("fff0cc");
    private static readonly Color Slate = new("344878");
    private static readonly Color Shade = new("645952");
    private static readonly Color Gold = new("ffc457");
    private static readonly Color Oak = new("93512a");
    private readonly BoxMesh _box = new();
    private readonly CylinderMesh _round = new() { Height = 1, RadialSegments = 12, Rings = 0 };
    private readonly CylinderMesh _spire = new() { Height = 1, RadialSegments = 12, Rings = 0, TopRadius = 0 };
    private readonly Dictionary<Mesh, List<(Transform3D Place, Color Tint)>> _parts = [];
    private SiegeStructureInfo _info = null!;
    private Material _material = null!;
    private int _level;
    private int _state = -1;

    public void Bind(SiegeStructureInfo info, int level, Material material)
    {
        _info = info;
        _material = material;
        _level = level;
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

    private void Wall(float depth, bool damaged)
    {
        var h = _level == 3 ? 0.80f : 0.67f;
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
                    Part(_box, Cap, side * 0.18f, h + 0.125f, i * depth / 10, 0.115f, 0.16f, 0.14f);
                }
            }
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
            Part(_round, Gold, 0, 0.95f, 0, 0.32f, 0.06f, 0.32f);
            for (var i = 0; i < 4; i++)
            {
                Part(_box, Gold, 0, 0.95f, 0, 0.05f, 0.04f, 0.48f, i * Mathf.Pi / 4);
            }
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
            Part(_round, Slate.Darkened(0.3f), 0, h + 0.10f, z, d * 1.21f, 0.07f, d * 1.21f);
            Part(_spire, Slate, 0, h + 0.12f + (d * 0.52f), z, d * 1.22f, d * 1.04f, d * 1.22f);
            Part(_spire, Gold, 0, h + 0.12f + d, z, d * 0.21f, d * 0.38f, d * 0.21f);
        }
    }

    private void Part(Mesh mesh, Color tint, float x, float y, float z, float width, float height, float depth, float turn = 0)
    {
        if (!_parts.TryGetValue(mesh, out var parts))
        {
            _parts[mesh] = parts = [];
        }

        var basis = new Basis(Vector3.Up, turn) * Basis.FromScale(new Vector3(width, height, depth));
        parts.Add((new Transform3D(basis, new Vector3(x, y, z)), tint));
    }
}
