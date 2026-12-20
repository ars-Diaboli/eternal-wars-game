using System.Buffers;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Reuse the batch's first draw and at most three more for a close grove.</summary>
internal sealed class SceneryCasters(MultiMeshInstance3D owner, ShadowFrustum view, bool winter, TreeShadowLevels? tree = null)
{
    private const int Stride = CellBatch.Stride;
    private readonly ShadowGroup _group = new(IsTree(owner.Multimesh.Mesh.ResourceName));
    private readonly List<MultiMeshInstance3D> _draws = [owner];
    private MultiMeshInstance3D? _shadow;
    private int _treeLod;

    private static bool IsTree(string name) => name.StartsWith("tree_", StringComparison.Ordinal)
        || name.StartsWith("obstacle_weeping_willow_", StringComparison.Ordinal);

    private static Point3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    public void Reset(int capacity) => _group.Reset(capacity);

    public void Add(int slot, Aabb box) => _group.Add(slot, Point(box.GetCenter()), Point(box.Size) * 0.5f);

    public void Submit(Aabb bounds, float[] buffer)
    {
        var changed = _group.Update(view, Point(bounds.GetCenter()), Point(bounds.Size) * 0.5f);
        if (_group.Visible == 0)
        {
            if (changed) owner.Visible = false;
            return;
        }

        if (tree is not null && !LaunchArguments.FullTreeShadows && view.TreeLod != _treeLod)
        {
            _treeLod = view.TreeLod;
            changed |= SelectShadow(tree.For(_treeLod));
        }

        if (!changed) return;
        var slots = ArrayPool<int>.Shared.Rent(_group.Visible);
        var packed = ArrayPool<float>.Shared.Rent(buffer.Length);
        try
        {
            var draws = 0;
            for (var part = 0; part < _group.Parts; part++)
            {
                var count = _group.Gather(part, slots, out var low, out var high);
                if (count == 0) continue;
                if (draws == _draws.Count) _draws.Add(AddDraw(owner.Multimesh.Mesh, GeometryInstance3D.ShadowCastingSetting.On));
                var draw = _draws[draws++];
                var multi = draw.Multimesh;
                if (multi.InstanceCount < count) multi.InstanceCount = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)count);
                var output = packed.AsSpan(0, multi.InstanceCount * Stride);
                for (var i = 0; i < count; i++)
                {
                    buffer.AsSpan(slots[i] * Stride, Stride).CopyTo(output[(i * Stride)..]);
                }

                output[(count * Stride)..].Clear();
                // Authored LOD groups always keep the full fit. Only a tree split gets tighter bounds.
                var size = high - low;
                var fit = _group.Parts == 1 ? bounds : new Aabb(new(low.X, low.Y, low.Z), new(size.X, size.Y, size.Z));
                Upload(multi, fit, output, count);
                if (_shadow is { Visible: true })
                {
                    var depth = _shadow.Multimesh;
                    if (depth.InstanceCount != multi.InstanceCount) depth.InstanceCount = multi.InstanceCount;
                    Upload(depth, fit, output, count);
                }
                draw.Visible = true;
            }

            for (var i = draws; i < _draws.Count; i++) _draws[i].Visible = false;
        }
        finally
        {
            ArrayPool<int>.Shared.Return(slots);
            ArrayPool<float>.Shared.Return(packed);
        }
    }

    private static void Upload(MultiMesh multi, Aabb fit, Span<float> buffer, int count)
    {
        multi.CustomAabb = fit;
        RenderingServer.MultimeshSetBuffer(multi.GetRid(), buffer);
        multi.VisibleInstanceCount = count;
    }

    // A shadow-only draw is used only for unsplit groups. Switching between its
    // two meshes leaves the transform buffer intact. Returning from close zoom must refill it.
    private bool SelectShadow(ArrayMesh? mesh)
    {
        if (mesh is null)
        {
            if (_shadow is not null) _shadow.Visible = false;
            owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            return false;
        }

        var refill = _shadow is null || !_shadow.Visible;
        if (_shadow is null) _shadow = AddDraw(mesh, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        else _shadow.Multimesh.Mesh = mesh;
        _shadow.Visible = true;
        owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return refill;
    }

    private MultiMeshInstance3D AddDraw(Mesh mesh, GeometryInstance3D.ShadowCastingSetting casting)
    {
        var draw = new MultiMeshInstance3D
        {
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh,
            },
            CastShadow = casting,
            MaterialOverride = owner.MaterialOverride,
            MaterialOverlay = owner.MaterialOverlay,
            Layers = owner.Layers,
        };
        if (winter) draw.SetInstanceShaderParameter("winter_batch", true);
        owner.AddChild(draw);
        return draw;
    }

    public void Release()
    {
        if (_shadow is not null) ReleaseDraw(_shadow);
        for (var i = 1; i < _draws.Count; i++) ReleaseDraw(_draws[i]);
    }

    private static void ReleaseDraw(MultiMeshInstance3D draw)
    {
        var multi = draw.Multimesh;
        draw.Multimesh = null;
        draw.MaterialOverride = null;
        draw.MaterialOverlay = null;
        multi.Dispose();
    }
}
