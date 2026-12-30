using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Close draws use the wide region's slots, materials and wind roots. Keep each
/// draw for reuse when the camera returns, with independent fitted bounds and LOD history.</summary>
internal sealed class CloseTreeBatches(SceneryCasters wide)
{
    private sealed class Grove
    {
        public readonly MultiMeshInstance3D Node;
        public readonly SceneryCasters Casters;
        public Aabb? Bounds;
        public float MaxScaleSquared;
        public bool Dirty;

        public Grove(SceneryCasters wide) => Casters = wide.CreateGrove(out Node);
    }

    private readonly Dictionary<int, Grove> _groves = [];
    public bool Active { get; private set; }

    public void Add(int cell, int slot, Aabb box, Transform3D place, int capacity)
    {
        if (!_groves.TryGetValue(cell, out var grove)) _groves[cell] = grove = new Grove(wide);
        if (grove.Bounds is null)
        {
            grove.Casters.Reset(capacity);
            grove.MaxScaleSquared = 0;
            grove.Dirty = true;
        }

        grove.Bounds = grove.Bounds?.Merge(box) ?? box;
        var basis = place.Basis;
        grove.MaxScaleSquared = Math.Max(grove.MaxScaleSquared, Math.Max(basis.X.LengthSquared(),
            Math.Max(basis.Y.LengthSquared(), basis.Z.LengthSquared())));
        grove.Casters.Add(slot, box, place);
        Active = true;
    }

    public void Submit(float[] buffer, float lodBias)
    {
        foreach (var grove in _groves.Values)
        {
            if (grove.Bounds is not { } bounds) continue;
            if (grove.Dirty && grove.Node is SceneryBatch batch)
                batch.Bind(bounds, lodBias * Mathf.Sqrt(grove.MaxScaleSquared));
            grove.Dirty = false;
            grove.Casters.Submit(bounds, buffer);
        }
    }

    public void Hide()
    {
        if (!Active) return;
        foreach (var grove in _groves.Values)
        {
            grove.Node.Visible = false;
            grove.Bounds = null;
        }
        Active = false;
    }

    public void Release()
    {
        foreach (var grove in _groves.Values)
        {
            grove.Casters.Release();
            SceneryCasters.ReleaseDraw(grove.Node);
        }
    }
}
