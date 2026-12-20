using System.Buffers;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Reuse the batch's first draw and at most three more for a close grove.</summary>
internal sealed class SceneryCasters(MultiMeshInstance3D owner, ShadowFrustum view, bool winter)
{
    private const int Stride = CellBatch.Stride;
    private readonly ShadowGroup _group = new(IsTree(owner.Multimesh.Mesh.ResourceName));
    private readonly List<MultiMeshInstance3D> _draws = [owner];

    private static bool IsTree(string name) => name.StartsWith("tree_", StringComparison.Ordinal)
        || name.StartsWith("obstacle_weeping_willow_", StringComparison.Ordinal);

    private static Point3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    public void Reset(int capacity) => _group.Reset(capacity);

    public void Add(int slot, Aabb box) => _group.Add(slot, Point(box.GetCenter()), Point(box.Size) * 0.5f);

    public void Submit(Aabb bounds, float[] buffer)
    {
        if (!_group.Update(view, Point(bounds.GetCenter()), Point(bounds.Size) * 0.5f)) return;
        if (_group.Visible == 0)
        {
            owner.Visible = false;
            return;
        }

        var slots = ArrayPool<int>.Shared.Rent(_group.Visible);
        var packed = ArrayPool<float>.Shared.Rent(buffer.Length);
        try
        {
            var draws = 0;
            for (var part = 0; part < _group.Parts; part++)
            {
                var count = _group.Gather(part, slots, out var low, out var high);
                if (count == 0) continue;
                if (draws == _draws.Count) AddDraw();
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
                multi.CustomAabb = _group.Parts == 1 ? bounds : new Aabb(new(low.X, low.Y, low.Z), new(size.X, size.Y, size.Z));
                RenderingServer.MultimeshSetBuffer(multi.GetRid(), output);
                multi.VisibleInstanceCount = count;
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

    private void AddDraw()
    {
        var draw = new MultiMeshInstance3D
        {
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = owner.Multimesh.Mesh,
            },
            MaterialOverride = owner.MaterialOverride,
            MaterialOverlay = owner.MaterialOverlay,
            Layers = owner.Layers,
        };
        if (winter) draw.SetInstanceShaderParameter("winter_batch", true);
        owner.AddChild(draw);
        _draws.Add(draw);
    }

    public void Release()
    {
        for (var i = 1; i < _draws.Count; i++)
        {
            var draw = _draws[i];
            var multi = draw.Multimesh;
            draw.Multimesh = null;
            draw.MaterialOverride = null;
            draw.MaterialOverlay = null;
            multi.Dispose();
        }
    }
}
