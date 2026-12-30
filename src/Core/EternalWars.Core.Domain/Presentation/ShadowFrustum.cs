using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Can a wind-expanded box, or its shadow on this map level, reach the camera?</summary>
public sealed class ShadowFrustum
{
    private readonly record struct Side(Plane Plane, Vector3 AbsoluteNormal, float Speed);

    private readonly Side[] _sides = new Side[6];
    private float _floor;
    private float _spread;
    private bool _ready;
    private Plane _lastSplit;
    private ShadowReceivers? _receivers;
    private Vector3 _sweep;
    private int _level;

    /// <summary>Outward facing, normalized camera planes and the direction light travels.</summary>
    public void Set(ReadOnlySpan<Plane> planes, Vector3 light, float floor, float distance = float.PositiveInfinity,
        bool fourCascades = true, Plane lastSplit = default, LeafProjection leaves = default,
        ShadowReceivers? receivers = null, int level = 0, Vector3 eye = default, bool sunSettled = true,
        Vector3 treeForward = default)
    {
        _ready = planes.Length == _sides.Length && light.Y < -0.001f;
        // The four-cascade sun reaches its 24 m minimum range at 12 m from the focus.
        CloseTrees = _ready && distance < SceneryDetailBands.CloseRegionDistance;
        Close = CloseTrees && fourCascades;
        TreeLod = _ready ? SelectTreeLod(distance) : 0;
        // Keep the close four-cascade partition. At travel and overview its
        // independent shadow draw can retain casters outside the colour pass.
        TreeForward = _ready && (!fourCascades || TreeLod > 0) && float.IsFinite(distance) ? treeForward : default;
        StaticLight = TreeLod > 0 && fourCascades && sunSettled ? light : default;
        Leaves = TreeLod > 0 ? leaves : default;
        _receivers = TreeLod > 0 && receivers?.Covers(level, eye) == true ? receivers : null;
        _level = level;
        // A caster beyond this plane may still reach an earlier cascade when the sun
        // shines towards the camera. This estimate only guides grouping, never visibility.
        _lastSplit = fourCascades && TreeLod > 0 && Vector3.Dot(lastSplit.Normal, light) > 0 ? lastSplit : default;
        if (!_ready) return;

        _floor = floor;
        var perMetreDown = light / -light.Y;
        _sweep = perMetreDown;
        // A 1.45° half-disc adds at most 0.028 / sin(elevation)² to the horizontal
        // reach per metre down (minimum elevation 24°). Keep extra filtering room at noon.
        _spread = Math.Max(0.07f, 0.028f * perMetreDown.LengthSquared());
        for (var i = 0; i < planes.Length; i++)
        {
            var plane = planes[i];
            _sides[i] = new(plane, Vector3.Abs(plane.Normal), Vector3.Dot(plane.Normal, perMetreDown));
        }
    }

    internal bool Close { get; private set; }

    /// <summary>Use small tree regions at close travel distances, including on the two-cascade preset.</summary>
    public bool CloseTrees { get; private set; }

    /// <summary>A nonzero forward axis requests a separate front-to-back camera list for cutout trees (ADR-729).</summary>
    public Vector3 TreeForward { get; private set; }

    internal bool InCamera(Vector3 centre, Vector3 halfSize)
    {
        // The original wind-expanded box, plus room for lens jitter at the screen edge.
        foreach (ref readonly var side in _sides.AsSpan())
        {
            if (Plane.DotCoordinate(side.Plane, centre) > Vector3.Dot(side.AbsoluteNormal, halfSize) + 0.1f) return false;
        }

        return true;
    }

    /// <summary>Minimum imported level for opaque wood in the shadow pass. Zero keeps ordinary casting.</summary>
    public int TreeLod { get; private set; }
    public Vector3 StaticLight { get; private set; }
    internal LeafProjection Leaves { get; private set; }

    internal bool CanSplitShadows => _lastSplit.Normal != Vector3.Zero;

    internal float BeyondSplit(Vector3 centre, Vector3 halfSize) =>
        Plane.DotCoordinate(_lastSplit, centre) - Vector3.Dot(Vector3.Abs(_lastSplit.Normal), halfSize);

    // Keep a metre of hysteresis when zooming back in. Never simplify a split group.
    private int SelectTreeLod(float distance)
    {
        if (!float.IsFinite(distance) || distance < (TreeLod == 0 ? 13f : 12f)) return 0;
        return distance >= (TreeLod == 2 ? 23f : 24f) ? 2 : 1;
    }

    /// <summary>
    /// Clip the box's travel down to the lowest receiver against all six half-spaces.
    /// A shared interval is necessary, not sufficient. Ambiguous corners stay in the draw.
    /// </summary>
    public bool CanReach(Vector3 centre, Vector3 halfSize)
    {
        if (!_ready) return true;

        var enter = 0f;
        var leave = Math.Max(0f, centre.Y + halfSize.Y - _floor);
        var margin = 0.3f + (_spread * leave);
        foreach (ref readonly var side in _sides.AsSpan())
        {
            var gap = Plane.DotCoordinate(side.Plane, centre) - Vector3.Dot(side.AbsoluteNormal, halfSize) - margin;
            if (side.Speed < 0f)
            {
                if (gap > 0f) enter = Math.Max(enter, -gap / side.Speed);
            }
            else if (side.Speed > 0f)
            {
                leave = Math.Min(leave, -gap / side.Speed);
            }
            else if (gap > 0f)
            {
                return false;
            }

            if (enter > leave) return false;
        }

        // Never trim a visible box. Only the portion of the swept box that can enter
        // the view needs a receiver, including soft edges on either side of the ray.
        if (enter <= 0 || _receivers is null) return true;
        return !_receivers.BelowGround(_level, centre + (_sweep * enter), centre + (_sweep * leave),
            halfSize + new Vector3(margin, 0, margin));
    }
}
