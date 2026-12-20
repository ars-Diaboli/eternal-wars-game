using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Stable logical slots, grouped for drawing only when the camera or the available copies change.</summary>
public sealed class ShadowGroup(bool trees)
{
    private readonly record struct Copy(int Slot, Vector3 Centre, Vector3 HalfSize);

    private Copy[] _copies = [];
    private int _count;
    private bool[] _included = [];
    private bool _dirty;
    private Vector3 _middle;
    private bool _split;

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
    }

    public void Add(int slot, Vector3 centre, Vector3 halfSize) => _copies[_count++] = new(slot, centre, halfSize);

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

    /// <summary>Gather original slot indices and wind-expanded bounds for one draw.</summary>
    public int Gather(int part, Span<int> slots, out Vector3 low, out Vector3 high)
    {
        low = new(float.PositiveInfinity);
        high = new(float.NegativeInfinity);
        var count = 0;
        for (var i = 0; i < _count; i++)
        {
            if (!_included[i]) continue;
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
