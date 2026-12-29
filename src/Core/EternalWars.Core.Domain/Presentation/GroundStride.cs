using System.Runtime.CompilerServices;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One distance-based sample. Footprints stay in path space during support,
/// even on moves where the cadence limit makes the stride longer than a leg.</summary>
internal readonly struct GroundStride
{
    [InlineArray(6)]
    private struct Poses
    {
        private LegPose _first;
    }

    private readonly Poses _poses;
    private readonly GroundRig? _rig;
    internal float Lift { get; }

    internal GroundStride(GroundRig rig, MotionStyle style, float advance, float distance, float cycles, float blend)
    {
        if (distance <= .00001f) return;
        _rig = rig;
        var stride = distance / cycles;
        var along = advance * distance;
        var phase = advance * cycles * MathF.Tau;
        var grouped = style.Gait is Gait.Gallop or Gait.Bound;
        var spring = style.Gait switch
        {
            Gait.Gallop or Gait.Bound => .056f,
            Gait.Run => .043f,
            Gait.Lumber or Gait.Crawl or Gait.Scuttle => .012f,
            _ => .021f,
        };
        var strength = Math.Min(1, distance / .45f);
        var lift = blend * strength * spring * (.45f - MathF.Cos(grouped ? phase : 2 * phase));
        Span<FootTarget> targets = stackalloc FootTarget[rig.Legs.Length];
        for (var i = 0; i < targets.Length; ++i)
        {
            var leg = rig.Legs[i];
            var target = Target(leg, style, along, distance, stride, strength);
            targets[i] = target;
            // All supports share one pelvis. Lower it enough to reach the most
            // extended foot before solving any knee. Keep a little flex in reserve.
            lift = Math.Min(lift, leg.MaxLift(target) - .009f * blend * strength);
        }
        Lift = lift;
        for (var i = 0; i < targets.Length; ++i)
            _poses[i] = rig.Legs[i].Solve(targets[i], lift);
    }

    internal bool TryRotation(MotionChannel channel, out JointAngles rotation)
    {
        rotation = default;
        if (_rig is null) return false;
        // Keep the entire support chain in the path frame. Upper-body joints
        // above it still counter-rotate, and the pelvis still rises and falls.
        if (channel.Joint == CreatureJoint.Body || (_rig.HoldSpine && channel.Joint == CreatureJoint.Spine))
            return true;
        if (!_rig.Find(channel, out var link)) return false;
        var pose = _poses[link.Leg];
        rotation = link.Link switch { 0 => pose.Hip, 1 => pose.Knee, _ => pose.Ankle };
        return true;
    }

    private static FootTarget Target(GroundLeg leg, MotionStyle style, float along, float distance, float stride, float strength)
    {
        // Find the two neighbouring footprints. At either end use the actual
        // sculpted stance, skipping a partial step too short to lift the limb.
        var phase = leg.Phase(style);
        var a = (MathF.Floor(along / stride - phase) + phase) * stride;
        var b = a + stride;
        if (a < .2f * stride) a = 0;
        if (b < .2f * stride) b += stride;
        if (distance - a < .2f * stride) a = Math.Max(0, a - stride);
        if (distance - b < .2f * stride) b = distance;
        var gap = b - a;
        var run = style.Gait is Gait.Run or Gait.Bound or Gait.Gallop;
        var duty = run ? .39f : .52f + .07f * style.Weight;
        var half = Math.Min(.5f * duty * stride, .345f * leg.Length);
        var start = a == 0;
        var finish = b == distance;
        var from = start ? leg.RestX : leg.Bias;
        var to = finish ? leg.RestX : leg.Bias;
        var leave = Math.Min(half, gap * (start ? .21f : .38f));
        var land = Math.Min(half, gap * (finish ? .21f : .38f));
        // A trailing foot already extended behind the hip must lift first.
        if (start) leave = Math.Min(leave, Math.Max(0, .35f * leg.Length + from));
        if (finish) land = Math.Min(land, Math.Max(0, .35f * leg.Length - to));
        var y0 = start ? 0 : -leg.Clearance;
        var y1 = finish ? 0 : -leg.Clearance;
        if (along <= a + leave) return new(from - (along - a), y0, 0);
        if (along >= b - land) return new(to + (b - along), y1, 0);

        // A Hermite return has unit backward velocity at both contacts. Dampen
        // only its interior tangents on long leaps so it cannot overextend.
        var span = gap - leave - land;
        var u = (along - a - leave) / span;
        var v = 1 - u;
        var ease = StepEasing.Smooth(u);
        var arch = 16 * u * u * v * v;
        var tangent = span * u * v * (u - v) / (1 + 9 * span / leg.Length * u * v);
        var x = (1 - ease) * (from - leave) + ease * (to + land) + tangent;
        // Partial first and final steps have less time for a high knee lift.
        strength *= Math.Min(1, gap / stride);
        var height = run ? .26f : style.Gait == Gait.Scuttle ? .105f : .155f;
        var rise = height * Math.Min(leg.Length, leg.Drop * 1.15f) * strength * arch * (1.28f - .56f * u);
        var roll = (run ? 1.4f : 1) * strength * arch * (1.4f * u - .87f);
        return new(x, rise + (1 - ease) * y0 + ease * y1, roll);
    }
}
