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
    private readonly StaticShadowCache? _cache = tree is null && LaunchArguments.StaticShadows
        ? StaticShadowCache.For(owner) : null;

    private static bool IsTree(string name) => name.StartsWith("tree_", StringComparison.Ordinal)
        || name.StartsWith("obstacle_weeping_willow_", StringComparison.Ordinal);

    private static Point3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    public void Reset(int capacity) => _group.Reset(capacity);

    public void ClearStaticShadow() => _cache?.Clear();

    public void Add(int slot, Aabb box, Transform3D place)
    {
        var centre = Point(box.GetCenter());
        var half = Point(box.Size) * 0.5f;
        if (tree is null || LaunchArguments.FullTreeShadows)
        {
            _group.Add(slot, centre, half);
            return;
        }

        var shadow = LaunchArguments.WideTreeBounds ? box : tree.ShadowBounds(box, place);
        _group.AddTree(slot, centre, half, UpperScale(place.Basis), Point(shadow.GetCenter()), Point(shadow.Size) * 0.5f);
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
        _cache?.Update(view.StaticLight, changed, _group, buffer, bounds);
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
                refill = UpdateShadows(tree);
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
                    var mirror = _group.SeparateFar ? null : shadow?.Multimesh;
                    var count = _group.Gather(part, slots, out var low, out var high, shadow: mirror is not null);
                    if (count == 0) continue;
                    if (draws == _draws.Count) _draws.Add(AddDraw(owner.Multimesh.Mesh, GeometryInstance3D.ShadowCastingSetting.On));
                    var draw = _draws[draws++];
                    var fit = _group.Parts == 1 ? bounds : Fit(low, high);
                    if (draw is SceneryBatch batch && owner is SceneryBatch primary)
                    {
                        batch.Bind(fit, primary.FittedBias);
                    }
                    var mirrorFit = mirror is null || LaunchArguments.WideTreeBounds ? bounds : Fit(low, high);
                    Upload(draw.Multimesh, fit, buffer, slots, packed, count, mirror, mirrorFit);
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
                var count = _group.Gather(0, slots, out var low, out var high, shadow: true);
                Upload(shadow.Multimesh, LaunchArguments.WideTreeBounds ? bounds : Fit(low, high), buffer, slots, packed, count);
            }
        }
        finally
        {
            ArrayPool<int>.Shared.Return(slots);
            ArrayPool<float>.Shared.Return(packed);
        }
    }

    private bool UpdateShadows(TreeShadowLevels levels)
    {
        var budget = _group.LeafBudgets(view, together: true).Near;
        var mergedLeaves = _nearLeaves;
        var (mesh, triangles) = levels.For(view.TreeLod, budget, ref mergedLeaves);
        // A fixed 2,000 triangles per tree reproduces the eight/six-copy control.
        var refill = _group.UpdateShadowSplit(view, LaunchArguments.FixedTreeBatches && mesh is not null ? 2_000 : triangles);
        ArrayMesh? distant = null;
        if (_group.SeparateFar)
        {
            var (near, far) = _group.LeafBudgets(view);
            mesh = levels.For(view.TreeLod, near, ref _nearLeaves).Mesh;
            distant = levels.For(view.TreeLod, far, ref _farLeaves).Mesh;
        }
        else
        {
            _nearLeaves = mergedLeaves;
            _farLeaves = 0;
        }

        return SelectShadow(mesh, distant) || refill;
    }

    private static Aabb Fit(Point3 low, Point3 high)
    {
        var size = high - low;
        return new Aabb(new(low.X, low.Y, low.Z), new(size.X, size.Y, size.Z));
    }

    private static void Upload(MultiMesh multi, Aabb fit, float[] buffer, int[] slots, float[] packed, int count,
        MultiMesh? mirror = null, Aabb mirrorFit = default)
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
        SubmitBuffer(mirror, mirrorFit, output, count);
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
        MultiMeshInstance3D draw = owner is SceneryBatch && casting != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly
            ? new SceneryBatch() : new MultiMeshInstance3D();
        draw.Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh,
        };
        draw.CastShadow = casting;
        draw.MaterialOverride = owner.MaterialOverride;
        draw.MaterialOverlay = owner.MaterialOverlay;
        draw.Layers = owner.Layers;
        if (casting != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly)
            draw.SetInstanceShaderParameter("scenery_batch", true);
        if (winter && (casting != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly || LaunchArguments.FullShadowMaterials))
            draw.SetInstanceShaderParameter("winter_batch", true);
        owner.AddChild(draw);
        return draw;
    }

    public void Release()
    {
        _cache?.Clear();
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
