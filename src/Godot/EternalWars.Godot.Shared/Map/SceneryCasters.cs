using System.Buffers;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Keep camera-visible trees separate from off-screen casters.
/// Four-cascade close views retain their spatially split groves.</summary>
internal sealed class SceneryCasters(MultiMeshInstance3D owner, ShadowFrustum view, bool winter, TreeShadowLevels? tree = null,
    TreeWindBatch? wind = null)
{
    private const int Stride = CellBatch.Stride;
    private readonly ShadowGroup _group = new(IsTree(owner.Multimesh.Mesh.ResourceName));
    private readonly List<MultiMeshInstance3D> _draws = [owner];
    private MultiMeshInstance3D? _shadow;
    private MultiMeshInstance3D? _farShadow;
    private MultiMeshInstance3D? _fullShadow;
    private bool _ordered;
    private ArrayMesh? _nearMesh;
    private ArrayMesh? _farMesh;
    private int _nearLeaves;
    private int _farLeaves;
    private readonly StaticShadowCache? _cache = tree is null && LaunchArguments.CachedShadows
        ? StaticShadowCache.For(owner) : null;

    private static bool IsTree(string name) => name.StartsWith("tree_", StringComparison.Ordinal)
        || name.StartsWith("obstacle_weeping_willow_", StringComparison.Ordinal);

    private static Point3 Point(Vector3 v) => new(v.X, v.Y, v.Z);

    public void Reset(int capacity)
    {
        _group.Reset(capacity);
        _ordered = false;
    }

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
            _ordered = false;
            if (changed) owner.Visible = false;
            return;
        }

        // Only RegionBatches' verified wood/cutout pair may be reordered. Its original
        // fitted bounds still select colour LOD, even when the camera prefix is empty.
        var ordered = tree is not null && view.TreeForward != default;
        var cameraChanged = ordered ? _group.UpdateCamera(view, rebuild: !_ordered) : changed || _ordered;
        _ordered = ordered;
        var shadow = ChooseShadow(out var refill);
        if (!changed && !cameraChanged && !refill) return;
        var slots = ArrayPool<int>.Shared.Rent(_group.Visible);
        var packed = ArrayPool<float>.Shared.Rent(buffer.Length);
        try
        {
            if (cameraChanged) UploadCamera(bounds, buffer, slots, packed, shadow);
            if (shadow is not null && (!ordered || changed || refill))
                UploadShadows(bounds, buffer, slots, packed, shadow, cameraChanged);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(slots);
            ArrayPool<float>.Shared.Return(packed);
        }
    }

    private MultiMeshInstance3D? ChooseShadow(out bool refill)
    {
        refill = false;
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
        if (_ordered && shadow is null && _group.CameraCount < _group.Visible)
        {
            // Close zoom and models without private shadow LODs still need every
            // off-screen caster. Use the original mesh, materials and batch uniforms.
            if (_fullShadow is not { Visible: true })
            {
                _fullShadow ??= AddDraw(owner.Multimesh.Mesh, GeometryInstance3D.ShadowCastingSetting.On);
                _fullShadow.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
                _fullShadow.Visible = true;
                owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                refill = true;
            }
            shadow = _fullShadow;
        }
        else if (_fullShadow is { Visible: true })
        {
            _fullShadow.Visible = false;
            if (shadow is null) owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        }

        return shadow;
    }

    private void UploadCamera(Aabb bounds, float[] buffer, int[] slots, float[] packed, MultiMeshInstance3D? shadow)
    {
        if (_ordered)
        {
            // Hiding the parent also hides its shadow children. A zero prefix
            // leaves their independent caster buffers active (ADR-729).
            if (_group.CameraCount == 0) owner.Multimesh.VisibleInstanceCount = 0;
            else
            {
                _group.GatherCamera(slots);
                Upload(owner.Multimesh, bounds, buffer, slots, packed, _group.CameraCount);
            }
            if (owner is SceneryBatch primary) primary.Bind(bounds, primary.FittedBias);
            owner.Visible = true;
            for (var i = 1; i < _draws.Count; i++) _draws[i].Visible = false;
        }
        else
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
    }

    private void UploadShadows(Aabb bounds, float[] buffer, int[] slots, float[] packed, MultiMeshInstance3D shadow, bool cameraChanged)
    {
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
        else if (_ordered || !cameraChanged)
        {
            // Only camera copies were sorted. The light retains its stable slots.
            var count = _group.Gather(0, slots, out var low, out var high, shadow: true);
            if (shadow is SceneryBatch batch && owner is SceneryBatch primary) batch.Bind(bounds, primary.FittedBias);
            var fit = shadow == _fullShadow || LaunchArguments.WideTreeBounds ? bounds : Fit(low, high);
            Upload(shadow.Multimesh, fit, buffer, slots, packed, count);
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

    private void Upload(MultiMesh multi, Aabb fit, float[] buffer, int[] slots, float[] packed, int count,
        MultiMesh? mirror = null, Aabb mirrorFit = default)
    {
        if (multi.InstanceCount < count) multi.InstanceCount = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)count);
        var output = packed.AsSpan(0, multi.InstanceCount * Stride);
        for (var i = 0; i < count; i++)
        {
            buffer.AsSpan(slots[i] * Stride, Stride).CopyTo(output[(i * Stride)..]);
        }

        output[(count * Stride)..].Clear();
        SubmitBuffer(multi, fit, output, count, slots);
        if (mirror is null) return;
        if (mirror.InstanceCount != multi.InstanceCount) mirror.InstanceCount = multi.InstanceCount;
        SubmitBuffer(mirror, mirrorFit, output, count, slots);
    }

    private void SubmitBuffer(MultiMesh multi, Aabb fit, Span<float> output, int count, int[] slots)
    {
        var cached = wind is { Enabled: true };
        if (wind is not null && multi.UseCustomData != cached)
        {
            var capacity = multi.InstanceCount;
            multi.InstanceCount = 0;
            multi.UseCustomData = cached;
            multi.InstanceCount = capacity;
        }
        multi.CustomAabb = fit;
        if (cached) wind!.Upload(multi, output, slots.AsSpan(0, count));
        else RenderingServer.MultimeshSetBuffer(multi.GetRid(), output);
        multi.VisibleInstanceCount = count;
    }

    // Changing the mesh on a populated MultiMesh can stall the renderer. The
    // current slots are already available to refill it during this submission.
    private static bool SwitchMesh(MultiMesh multi, ArrayMesh mesh)
    {
        if (multi.Mesh == mesh) return false;
        multi.InstanceCount = 0;
        multi.Mesh = mesh;
        return true;
    }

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
        else refill |= SwitchMesh(_shadow.Multimesh, mesh);
        if (_farShadow is not null && distant is not null) refill |= SwitchMesh(_farShadow.Multimesh, distant);
        _shadow.Visible = true;
        owner.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return refill;
    }

    // Each close region has its own camera and caster history. It reads the same logical
    // slots and wind atlas as the wide drawing, whose visibility switches independently.
    public SceneryCasters CreateGrove(out MultiMeshInstance3D node)
    {
        node = AddDraw(owner.Multimesh.Mesh, GeometryInstance3D.ShadowCastingSetting.On, sibling: true);
        return new SceneryCasters(node, view, winter, tree, wind);
    }

    private MultiMeshInstance3D AddDraw(Mesh mesh, GeometryInstance3D.ShadowCastingSetting casting, bool sibling = false)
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
        {
            draw.SetInstanceShaderParameter("scenery_batch", true);
            draw.SetInstanceShaderParameter("scenery_contact", owner.GetInstanceShaderParameter("scenery_contact"));
        }
        if (winter && (casting != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly || LaunchArguments.FullShadowMaterials))
            draw.SetInstanceShaderParameter("winter_batch", true);
        if (sibling)
        {
            draw.Name = $"CloseTrees{draw.GetInstanceId()}";
            draw.Visible = false;
            owner.GetParent().AddChild(draw);
        }
        else owner.AddChild(draw);
        return draw;
    }

    public void Release()
    {
        _cache?.Clear();
        if (_shadow is not null) ReleaseDraw(_shadow);
        if (_farShadow is not null) ReleaseDraw(_farShadow);
        if (_fullShadow is not null) ReleaseDraw(_fullShadow);
        for (var i = 1; i < _draws.Count; i++) ReleaseDraw(_draws[i]);
    }

    internal static void ReleaseDraw(MultiMeshInstance3D draw)
    {
        if (draw is SceneryBatch batch) batch.ReleaseCaster();
        var multi = draw.Multimesh;
        draw.Multimesh = null;
        draw.MaterialOverride = null;
        draw.MaterialOverlay = null;
        multi.Dispose();
    }
}
