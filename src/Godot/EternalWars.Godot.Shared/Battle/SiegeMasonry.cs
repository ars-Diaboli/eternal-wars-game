using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>Shared shapes and faction finishes. Each assembly owns its instance buffers.</summary>
internal abstract partial class SiegeMasonry : Node3D
{
    protected Material Paint { get; private set; } = null!;
    protected string? Town { get; private set; }
    protected SiegeLook Look { get; private set; } = SiegeLook.Default;
    protected Color Stone => Town == TownIds.Haven ? new("dbccb1") : Look.Stone;
    protected Color Cap => Town switch
    {
        TownIds.Haven => new("fff0cc"),
        TownIds.Inferno => new("ae4930"),
        TownIds.Dungeon => new("bfb4cf"),
        TownIds.Necropolis => new("988e88"),
        TownIds.SwampBestiary => new("d5bd85"),
        _ => Stone.Lightened(0.27f),
    };
    protected Color Slate => Town switch
    {
        TownIds.Haven => new("344878"),
        TownIds.Academy => new("3b928d"),
        TownIds.Conflux => new("428b83"),
        _ => Look.Roof,
    };
    protected Color Shade => Stone.Darkened(0.53f);
    protected Color Gold => Town switch
    {
        TownIds.Necropolis => new("a6f6ef"),
        TownIds.Sylvan => new("ffd880"),
        TownIds.Conflux => new("b884ff"),
        TownIds.Dungeon => new("dc90ff"),
        TownIds.Inferno => new("ff791b"),
        TownIds.Stronghold or TownIds.DragonUtopia => new("ecd9a3"),
        _ => new("ffc457"),
    };
    protected Color Oak => Town == TownIds.Haven ? new("93512a") : Look.Gate;
    protected static SphereMesh Dome { get; } = new() { Radius = 0.5f, Height = 1, RadialSegments = 8, Rings = 4 };
    protected static CylinderMesh Pyramid { get; } = new() { Height = 1, RadialSegments = 4, Rings = 0, TopRadius = 0 };
    protected static BoxMesh Box { get; } = new();
    protected static CylinderMesh Round { get; } = new() { Height = 1, RadialSegments = 12, Rings = 0 };
    protected static CylinderMesh Spire { get; } = new() { Height = 1, RadialSegments = 12, Rings = 0, TopRadius = 0 };
    private readonly Dictionary<Mesh, List<(Transform3D Place, Color Tint)>> _parts = [];

    protected void Configure(SiegeLayout layout, Material material)
    {
        Town = layout.Town?.Value;
        Look = SiegeLook.Of(layout.Town);
        Paint = material;
    }

    protected void ClearParts()
    {
        foreach (var child in GetChildren())
        {
            if (child is MultiMeshInstance3D group) Release(group);
            RemoveChild(child);
            child.QueueFree();
        }
    }

    protected void Upload()
    {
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

            AddChild(new MultiMeshInstance3D { Multimesh = batch, MaterialOverride = Paint });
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

    protected void Part(Mesh mesh, Color tint, float x, float y, float z, float width, float height, float depth, float turn = 0, float lean = 0)
    {
        if (!_parts.TryGetValue(mesh, out var parts))
        {
            _parts[mesh] = parts = [];
        }

        var basis = new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, lean) * Basis.FromScale(new Vector3(width, height, depth));
        parts.Add((new Transform3D(basis, new Vector3(x, y, z)), tint));
    }
}
