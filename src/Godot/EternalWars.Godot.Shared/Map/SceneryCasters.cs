using System.Buffers;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Close groves split the visible draw. At travel zoom only tree shadows can split.</summary>
internal sealed class SceneryCasters(MultiMeshInstance3D owner, ShadowFrustum view, bool winter, TreeShadowLevels? tree = null)
{
    private const int Stride = CellBatch.Stride;
    private readonly ShadowGroup _group = new(IsTree(owner.Multimesh.Mesh.ResourceName));
    private readonly List<MultiMeshInstance3D> _draws = [owner];
    private MultiMeshInstance3D? _shadow;
    private MultiMeshInstance3D? _farShadow;
    private ArrayMesh? _nearMesh;
    private ArrayMesh? _farMesh;
    private int _nearLeaves;
    private int _farLeaves;

    private static bool IsTree(string name) => name.StartsWith("tree_", StringComparison.Ordinal)
        || name.StartsWith("obstacle_weeping_willow_", StringComparison.Ordinal);

    private static Point3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    public void Reset(int capacity) => _group.Reset(capacity);

    public void Add(int slot, Aabb box, Basis basis)
    {
        var scale = tree is null ? 1f : UpperScale(basis);
        _group.Add(slot, Point(box.GetCenter()), Point(box.Size) * 0.5f, scale);
    }

    // The largest squared stretch is bounded by the largest absolute row sum
    // of BᵀB. This also covers a rotated child under a nonuniform parent.
    private static float UpperScale(Basis basis)
    {
        var xy = Math.Abs(basis.X.Dot(basis.Y));
        var xz = Math.Abs(basis.X.Dot(basis.Z));
        var yz = Math.Abs(basis.Y.Dot(basis.Z));
        return MathF.Sqrt(Math.Max(basis.X.LengthSquared() + xy + xz,
            Math.Max(basis.Y.LengthSquared() + xy + yz, basis.Z.LengthSquared() + xz + yz)));
    }

    public void Submit(Aabb bounds, float[] buffer)
    {
        var changed = _group.Update(view, Point(bounds.GetCenter()), Point(bounds.Size) * 0.5f);
        if (_group.Visible == 0)
        {
            if (changed) owner.Visible = false;
            return;
        }

        var refill = false;
        if (tree is not null && !LaunchArguments.FullTreeShadows)
        {
            if (view.TreeLod != 0)
            {
                refill = _group.UpdateShadowSplit(view);
                var (near, far) = _group.LeafBudgets(view);
                var mesh = tree.For(view.TreeLod, near, ref _nearLeaves);
                var distant = _group.SeparateFar ? tree.For(view.TreeLod, far, ref _farLeaves) : null;
                refill |= SelectShadow(mesh, distant);
                if (!_group.SeparateFar) _farLeaves = 0;
            }
            else if (_nearMesh is not null)
            {
                SelectShadow(null, null);
                _nearLeaves = _farLeaves = 0;
            }
        }

        var shadow = _nearMesh is not null ? _shadow : null;
        if (!changed && !refill) return;
        var slots = ArrayPool<int>.Shared.Rent(_group.Visible);
        var packed = ArrayPool<float>.Shared.Rent(buffer.Length);
        try
        {
            if (changed)
            {
                var draws = 0;
                for (var part = 0; part < _group.Parts; part++)
                {
                    var count = _group.Gather(part, slots, out var low, out var high);
                    if (count == 0) continue;
                    if (draws == _draws.Count) _draws.Add(AddDraw(owner.Multimesh.Mesh, GeometryInstance3D.ShadowCastingSetting.On));
                    var draw = _draws[draws++];
                    var fit = _group.Parts == 1 ? bounds : Fit(low, high);
                    var mirror = _group.SeparateFar ? null : shadow?.Multimesh;
                    Upload(draw.Multimesh, fit, buffer, slots, packed, count, mirror);
                    draw.Visible = true;
                }

                for (var i = draws; i < _draws.Count; i++) _draws[i].Visible = false;
            }

            if (shadow is null) return;
            if (_farShadow is not null) _farShadow.Visible = _group.SeparateFar;
            if (_group.SeparateFar)
            {
                _farShadow ??= AddDraw(_farMesh!, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
                for (var part = 0; part < 2; part++)
                {
                    var count = _group.Gather(part, slots, out var low, out var high, shadow: true);
                    var draw = part == 0 ? shadow : _farShadow;
                    Upload(draw.Multimesh, Fit(low, high), buffer, slots, packed, count);
                }
            }
            else if (!changed)
            {
                // A merge or return from close zoom can leave the visible draw untouched.
                var count = _group.Gather(0, slots, out _, out _);
                Upload(shadow.Multimesh, bounds, buffer, slots, packed, count);
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(slots);
            ArrayPool<float>.Shared.Return(packed);
        }
    }

    private static Aabb Fit(Point3 low, Point3 high)
    {
        var size = high - low;
        return new Aabb(new(low.X, low.Y, low.Z), new(size.X, size.Y, size.Z));
    }

    private static void Upload(MultiMesh multi, Aabb fit, float[] buffer, int[] slots, float[] packed, int count, MultiMesh? mirror = null)
    {
        if (multi.InstanceCount < count) multi.InstanceCount = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)count);
        var output = packed.AsSpan(0, multi.InstanceCount * Stride);
        for (var i = 0; i < count; i++)
        {
            buffer.AsSpan(slots[i] * Stride, Stride).CopyTo(output[(i * Stride)..]);
        }

        output[(count * Stride)..].Clear();
        SubmitBuffer(multi, fit, output, count);
        if (mirror is null) return;
        if (mirror.InstanceCount != multi.InstanceCount) mirror.InstanceCount = multi.InstanceCount;
        SubmitBuffer(mirror, fit, output, count);
    }

    private static void SubmitBuffer(MultiMesh multi, Aabb fit, Span<float> output, int count)
    {
        multi.CustomAabb = fit;
        RenderingServer.MultimeshSetBuffer(multi.GetRid(), output);
        multi.VisibleInstanceCount = count;
    }

    // A detail change in either partition keeps the existing transform buffer.
    private bool SelectShadow(ArrayMesh? mesh, ArrayMesh? distant)
    {
        if (_nearMesh == mesh && _farMesh == distant) return false;
        (_nearMesh, _farMesh) = (mesh, distant);
        if (mesh is null)
        {
            if (_shadow is not null) _shadow.Visible = false;
            if (_farShadow is not null) _farShadow.Visible = false;
            owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
            return false;
        }

        var refill = _shadow is null || !_shadow.Visible;
        if (_shadow is null) _shadow = AddDraw(mesh, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        else _shadow.Multimesh.Mesh = mesh;
        if (_farShadow is not null && distant is not null) _farShadow.Multimesh.Mesh = distant;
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
        if (_farShadow is not null) ReleaseDraw(_farShadow);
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
