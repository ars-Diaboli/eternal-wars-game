using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Lengths in battle units, measured once from the fitted rest pose of this skin.</summary>
internal sealed class MotionRig
{
    internal Leg Left { get; }
    internal Leg Right { get; }
    internal float Reach { get; }
    internal float WingRate { get; }
    internal float HeadTravel { get; }
    internal float ArmTravel { get; }
    internal bool Quadruped { get; }
    internal bool Tentacles { get; }
    internal bool HasFeet => Left.Length > 0 && Right.Length > 0;

    internal MotionRig(IReadOnlyDictionary<string, Vector3> pivots)
    {
        ArgumentNullException.ThrowIfNull(pivots);
        var scale = pivots["Body_C"].Y / .39f;
        if (!(scale > 0)) throw new InvalidDataException("Invalid body height");
        Vector3 Point(string name) => pivots[name] / scale;
        float Span(string a, string b, float fallback) =>
            pivots.ContainsKey(a) && pivots.ContainsKey(b) ? Vector3.Distance(Point(a), Point(b)) : fallback;

        Leg Chain(string suffix)
        {
            if (!pivots.ContainsKey("Thigh_" + suffix) || !pivots.ContainsKey("Shin_" + suffix) ||
                !pivots.ContainsKey("Hoof_" + suffix)) return default;
            var hip = Point("Thigh_" + suffix);
            var knee = Point("Shin_" + suffix);
            var ankle = Point("Hoof_" + suffix);
            return new(knee - hip, ankle - knee);
        }

        Left = Chain("L");
        Right = Chain("R");
        Tentacles = pivots.ContainsKey("Thigh_L_0") && pivots.ContainsKey("Gaze_C");
        Quadruped = pivots.ContainsKey("Haunch_L") || pivots.ContainsKey("Foreleg_L");
        var support = pivots.Keys.Where(n => n.StartsWith("Haunch_", StringComparison.Ordinal)
            || n.StartsWith("Foreleg_", StringComparison.Ordinal) || n.StartsWith("Thigh_", StringComparison.Ordinal));
        var height = HasFeet ? (Left.Length + Right.Length) / 2 :
            support.Select(n => Point(n).Y).DefaultIfEmpty(.56f).Average();
        Reach = Math.Clamp(height / .56f, .62f, 1.32f);

        // A longer lever needs less angular travel for the same tip excursion.
        var wing = Span("Wing_L", "Forewing_L", Span("Shoulder_L", "Wrist_L", Span("HaloWing_L", "Forewing_L", .36f)));
        WingRate = Math.Clamp(MathF.Sqrt(.36f / Math.Max(.08f, wing)), .76f, 1.23f);
        var head = Span("Neck_C", "Skull_C", Span("Bite_C", "Skull_C", Span("Spine_C", "Skull_C", .34f)));
        HeadTravel = Math.Clamp(.34f / Math.Max(.12f, head), .62f, 1.16f);
        var arm = Span("UpperArm_R", "Elbow_R", Span("Fist_R", "Forearm_R", .16f));
        ArmTravel = Math.Clamp(.16f / Math.Max(.08f, arm), .74f, 1.22f);
    }

    /// <summary>Two-link sagittal solve. Each side starts in its own sculpted stance.</summary>
    internal readonly record struct Leg
    {
        private readonly float _upper, _lower, _hip, _knee, _restX;
        internal float Length => _upper + _lower;
        internal float Slack => Length - Drop;
        private float Drop { get; }

        internal Leg(Vector3 upper, Vector3 lower)
        {
            _upper = new Vector2(upper.X, upper.Y).Length();
            _lower = new Vector2(lower.X, lower.Y).Length();
            _hip = MathF.Atan2(upper.X, -upper.Y);
            _knee = MathF.Atan2(lower.X, -lower.Y) - _hip;
            Drop = -upper.Y - lower.Y;
            _restX = upper.X + lower.X;
        }

        internal FootPose Place(float x, float height, float roll, float blend)
        {
            // Blend the foot target in space. Blending the solved angles instead
            // makes the sole cut through the floor in a wide starting stance.
            x = _restX + blend * (x - _restX);
            var drop = Drop + blend * height;
            var d = Math.Clamp(MathF.Sqrt(x * x + drop * drop), Math.Abs(_upper - _lower) + .0001f, Length);
            var cos = (d * d - _upper * _upper - _lower * _lower) / (2 * _upper * _lower);
            // A Treant's rear root bends the other way.
            var knee = MathF.CopySign(MathF.Acos(Math.Clamp(cos, -1, 1)), _knee);
            var hip = MathF.Atan2(x, drop) - MathF.Atan2(_lower * MathF.Sin(knee), _upper + _lower * cos);
            return new(hip - _hip, knee - _knee, roll * blend - (hip - _hip) - (knee - _knee));
        }
    }
}

internal readonly record struct FootPose(float Hip, float Knee, float Ankle)
{
    internal JointAngles Rotation(CreatureJoint joint) => new(Pitch: joint switch
    {
        CreatureJoint.Thigh => Hip,
        CreatureJoint.Shin => Knee,
        _ => Ankle,
    });
}
