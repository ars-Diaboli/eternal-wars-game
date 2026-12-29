using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Bind the actual hip-to-foot chains once. Some hocks have opposite
/// gait labels from their hips and some "hooves" are front knees.</summary>
internal sealed class GroundRig
{
    private static readonly FootLandmark[] Biped =
    [
        new("Thigh_L", "Shin_L", "Hoof_L"),
        new("Thigh_R", "Shin_R", "Hoof_R"),
    ];

    internal GroundLeg[] Legs { get; }
    internal bool HoldSpine { get; }
    private readonly Dictionary<MotionChannel, (int Leg, int Link)> _links = [];

    internal GroundRig(IReadOnlyDictionary<string, Vector3> pivots, float scale, FootLandmark[]? feet)
    {
        feet ??= Biped;
        if (feet.Length is < 2 or > 6) throw new InvalidDataException("Expected two to six ground supports");
        Legs = new GroundLeg[feet.Length];
        var names = pivots.Keys.ToArray();
        var channels = MotionChannel.Read(names);
        MotionChannel Channel(string name) => channels[Array.IndexOf(names, name)];
        Vector3 Point(string name) => pivots[name] / scale;
        for (var i = 0; i < feet.Length; ++i)
        {
            var foot = feet[i];
            var hip = Channel(foot.Hip);
            _links.Add(hip, (i, 0));
            _links.Add(Channel(foot.Knee), (i, 1));
            if (foot.Ankle != null) _links.Add(Channel(foot.Ankle), (i, 2));
            var end = foot.Ankle == null ? new Vector3(foot.X, foot.Y, foot.Z) : Point(foot.Ankle);
            // The ghoul and kappa attach the front pair to the spine.
            HoldSpine |= hip.Joint == CreatureJoint.Foreleg && pivots.ContainsKey("Spine_C");
            Legs[i] = new(hip, Point(foot.Hip), Point(foot.Knee), end, foot.Ankle != null);
        }
    }

    internal bool Find(MotionChannel channel, out (int Leg, int Link) link) => _links.TryGetValue(channel, out link);
}

/// <summary>Rest lengths in the plane of travel. An articulated ankle compensates
/// both links. A fused paw instead pivots around its measured contact patch.</summary>
internal readonly struct GroundLeg
{
    private readonly MotionChannel _hip;
    private readonly float _upper, _lower, _thigh, _bend;
    private readonly Vector3 _upperArm, _lowerArm, _pole;
    internal float Length { get; }
    internal float RestX { get; }
    internal float Drop { get; }
    internal float Clearance { get; }
    internal float Bias { get; }

    internal GroundLeg(MotionChannel hip, Vector3 root, Vector3 joint, Vector3 end, bool ankle)
    {
        _hip = hip;
        var upper = joint - root;
        var lower = end - joint;
        _upper = new Vector2(upper.X, upper.Y).Length();
        _lower = new Vector2(lower.X, lower.Y).Length();
        Length = _upper + _lower;
        // A splayed knee can be almost directly above the hip in profile.
        // Keep its outward bend in 3D instead of collapsing the upper bone.
        if (!ankle && Math.Abs(upper.Z) > .42f * upper.Length())
        {
            _upperArm = upper;
            _lowerArm = lower;
            var axis = Vector3.Normalize(end - root);
            _pole = Vector3.Normalize(upper - axis * Vector3.Dot(axis, upper));
            _upper = upper.Length();
            _lower = lower.Length();
            var span = _upper + _lower;
            Length = MathF.Sqrt(span * span - (end.Z - root.Z) * (end.Z - root.Z));
        }
        _thigh = MathF.Atan2(upper.X, -upper.Y);
        _bend = Wrap(MathF.Atan2(lower.X, -lower.Y) - _thigh);
        RestX = end.X - root.X;
        Drop = root.Y - end.Y;
        Clearance = ankle ? 0 : Math.Max(0, Math.Min(end.Y, Length - Drop - .02f));
        // Retain a splayed insect stance while centering the stride of a walker.
        Bias = ankle ? 0 : Math.Clamp(RestX, -.33f * Length, .33f * Length) * .55f;
    }

    internal float Phase(MotionStyle style)
    {
        var side = _hip.Side * (style.Lead < .5f ? 1 : -1);
        var rear = _hip.Joint == CreatureJoint.Haunch;
        var front = _hip.Joint == CreatureJoint.Foreleg;
        var opposite = side < 0 ? .5f : 0;
        var shift = style.Gait switch
        {
            Gait.Gallop => (rear ? .5f : 0) + side * .084f,
            Gait.Bound => (rear ? .5f : 0) + side * .039f,
            Gait.Crawl => opposite + (front ? .25f : .115f * _hip.Offset),
            Gait.Prowl => opposite + (rear ? .26f : 0),
            Gait.Scuttle => opposite + .091f * _hip.Offset,
            _ => opposite + (rear ? .5f : 0),
        };
        return shift - MathF.Floor(shift);
    }

    internal float MaxLift(FootTarget target)
    {
        var d = MathF.Sqrt(Math.Max(0, Length * Length - target.X * target.X));
        return d - Drop + target.Rise;
    }

    internal LegPose Solve(FootTarget target, float lift)
    {
        var drop = Drop + lift - target.Rise;
        if (_pole != default) return Splayed(new Vector3(target.X, -drop, _upperArm.Z + _lowerArm.Z));
        var d2 = target.X * target.X + drop * drop;
        var cos = (d2 - _upper * _upper - _lower * _lower) / (2 * _upper * _lower);
        var knee = MathF.CopySign(MathF.Acos(Math.Clamp(cos, -1, 1)), _bend);
        var hip = MathF.Atan2(target.X, drop) - MathF.Atan2(_lower * MathF.Sin(knee), _upper + _lower * cos);
        var thigh = Wrap(hip - _thigh);
        var shin = knee - _bend;
        return new(new(Pitch: thigh), new(Pitch: shin), new(Pitch: target.Roll - thigh - shin));
    }

    private LegPose Splayed(Vector3 end)
    {
        var d = end.Length();
        var axis = end / d;
        var along = (d * d + _upper * _upper - _lower * _lower) / (2 * d);
        var height = MathF.Sqrt(Math.Max(0, _upper * _upper - along * along));
        var bend = Vector3.Normalize(_pole - axis * Vector3.Dot(axis, _pole));
        var knee = axis * along + bend * height;
        var hip = Align(_upperArm, knee);
        var shin = Quaternion.Conjugate(hip) * Align(_lowerArm, end - knee);
        return new(Angles(hip), Angles(shin), default);
    }

    private static Quaternion Align(Vector3 a, Vector3 b) =>
        Quaternion.Normalize(new Quaternion(Vector3.Cross(a, b), a.Length() * b.Length() + Vector3.Dot(a, b)));

    // Same Y, X, Z order as the game skeleton and the portable sampler.
    private static JointAngles Angles(Quaternion rotation)
    {
        var m = Matrix4x4.CreateFromQuaternion(rotation);
        return new(MathF.Asin(Math.Clamp(-m.M32, -1, 1)), MathF.Atan2(m.M31, m.M33), MathF.Atan2(m.M12, m.M22));
    }

    private static float Wrap(float angle) => MathF.IEEERemainder(angle, MathF.Tau);
}

internal readonly record struct FootTarget(float X, float Rise, float Roll);

internal readonly record struct LegPose(JointAngles Hip, JointAngles Knee, JointAngles Ankle);
