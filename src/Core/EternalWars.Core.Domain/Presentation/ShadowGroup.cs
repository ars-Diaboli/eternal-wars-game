using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Stable logical slots, grouped for drawing only when the camera or the available copies change.</summary>
public sealed class ShadowGroup(bool trees)
{
    private readonly record struct Copy(int Slot, Vector3 Centre, Vector3 HalfSize, float Scale);

    private Copy[] _copies = [];
    private int _count;
    private bool[] _included = [];
    private bool _dirty;
    private Vector3 _middle;
    private bool _split;
    private bool[] _far = [];
    public bool SeparateFar { get; private set; }

    public int Visible { get; private set; }
    public int Parts => _split ? 4 : 1;

    public void Reset(int capacity)
    {
        if (_copies.Length < capacity)
        {
            _copies = new Copy[capacity];
            _included = new bool[capacity];
        }

        _count = 0;
        _dirty = true;
        SeparateFar = false;
    }

    public void Add(int slot, Vector3 centre, Vector3 halfSize, float scale = 1) => _copies[_count++] = new(slot, centre, halfSize, scale);

    /// <summary>Each shadow draw must keep enough detail for its most demanding tree.</summary>
    public (float Near, float Far) LeafBudgets(ShadowFrustum view)
    {
        var near = float.PositiveInfinity;
        var far = float.PositiveInfinity;
        for (var i = 0; i < _count; i++)
        {
            if (!_included[i]) continue;
            ref readonly var copy = ref _copies[i];
            var budget = view.Leaves.Budget(copy.Centre, copy.HalfSize, copy.Scale);
            if (SeparateFar && _far[i]) far = Math.Min(far, budget);
            else near = Math.Min(near, budget);
        }

        return (near, SeparateFar ? far : 0);
    }

    /// <summary>Return true only when the renderer needs a fresh submission.</summary>
    public bool Update(ShadowFrustum view, Vector3 centre, Vector3 halfSize)
    {
        var changed = _dirty;
        _dirty = false;
        if (!view.CanReach(centre, halfSize))
        {
            changed |= Visible != 0;
            if (changed) Array.Clear(_included, 0, _count);
            _split = false;
            SeparateFar = false;
            Visible = 0;
            return changed;
        }

        Visible = 0;
        for (var i = 0; i < _count; i++)
        {
            ref readonly var copy = ref _copies[i];
            var include = view.CanReach(copy.Centre, copy.HalfSize);
            changed |= _included[i] != include;
            _included[i] = include;
            if (include) Visible++;
        }

        // At close range a wide crown group can intersect every cascade. Split the retained
        // trees around their own midpoint. Sparse groups cost more in draws than they save.
        var split = trees && view.Close && Visible >= 6;
        if (view.TreeLod == 0) SeparateFar = false;
        if (!changed && split == _split) return false;
        _split = split;
        if (split)
        {
            var low = new Vector3(float.PositiveInfinity);
            var high = new Vector3(float.NegativeInfinity);
            for (var i = 0; i < _count; i++)
            {
                if (!_included[i]) continue;
                low = Vector3.Min(low, _copies[i].Centre);
                high = Vector3.Max(high, _copies[i].Centre);
            }

            _middle = (low + high) * 0.5f;
        }

        return true;
    }

    /// <summary>Split only the shadow draw when enough copies can skip an entire cascade (ADR-709).</summary>
    public bool UpdateShadowSplit(ShadowFrustum view)
    {
        var wasSplit = SeparateFar;
        SeparateFar = false;
        // A second draw must save at least eight tree submissions. Keep an existing
        // split through small changes in count and distance to the boundary.
        var minimum = wasSplit ? 6 : 8;
        if (!trees || _split || Visible <= minimum || !view.CanSplitShadows) return wasSplit;
        if (_far.Length < _count) _far = new bool[_copies.Length];

        var changed = false;
        var farCount = 0;
        var crosses = false;
        var low = new Vector3(float.PositiveInfinity);
        var high = new Vector3(float.NegativeInfinity);
        for (var i = 0; i < _count; i++)
        {
            if (!_included[i])
            {
                _far[i] = false;
                continue;
            }

            ref readonly var copy = ref _copies[i];
            crosses |= view.BeyondSplit(copy.Centre, copy.HalfSize) <= 0;
            // Godot tests the enclosing box. In stable slot order, grow it only
            // while its nearest corner still clears the split, including wind.
            var nextLow = Vector3.Min(low, copy.Centre - copy.HalfSize);
            var nextHigh = Vector3.Max(high, copy.Centre + copy.HalfSize);
            var gap = view.BeyondSplit((nextLow + nextHigh) * 0.5f, (nextHigh - nextLow) * 0.5f);
            var far = gap > (wasSplit && _far[i] ? 0.02f : 0.1f);
            changed |= far != _far[i];
            _far[i] = far;
            if (!far) continue;
            farCount++;
            low = nextLow;
            high = nextHigh;
        }

        SeparateFar = crosses && farCount >= minimum;
        return wasSplit != SeparateFar || (SeparateFar && changed);
    }

    /// <summary>Gather original slot indices and wind-expanded bounds for one draw.</summary>
    public int Gather(int part, Span<int> slots, out Vector3 low, out Vector3 high, bool shadow = false)
    {
        low = new(float.PositiveInfinity);
        high = new(float.NegativeInfinity);
        var count = 0;
        for (var i = 0; i < _count; i++)
        {
            if (!_included[i]) continue;
            if (shadow && SeparateFar && _far[i] != (part == 1)) continue;
            ref readonly var copy = ref _copies[i];
            var p = copy.Centre;
            if (_split && (p.X < _middle.X ? 0 : 1) + (p.Z < _middle.Z ? 0 : 2) != part) continue;
            slots[count++] = copy.Slot;
            low = Vector3.Min(low, p - copy.HalfSize);
            high = Vector3.Max(high, p + copy.HalfSize);
        }

        return count;
    }
}
