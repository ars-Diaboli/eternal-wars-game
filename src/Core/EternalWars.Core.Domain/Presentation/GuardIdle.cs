using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Local rest-pose offsets over one repeating adventure idle. Front is +X, up is +Y.</summary>
public readonly record struct GuardIdle(float Phase, bool Flying)
{
    // One long look around, two breaths and four easy strokes. The outer heads trail the centre.
    public JointAngles Rotation(CreatureJoint joint, float side)
    {
        var t = MathF.Tau * Phase;
        var breath = MathF.Sin(2 * t);
        var look = MathF.Sin(t - side * 0.46f) * (0.65f + 0.35f * MathF.Cos(3 * t));
        var beat = MathF.Sin(4 * t);
        return joint switch
        {
            CreatureJoint.Spine or CreatureJoint.Rider => new(Yaw: 0.045f * look, Pitch: 0.036f * breath),
            CreatureJoint.Skull or CreatureJoint.Gaze => new(Yaw: 0.21f * look, Pitch: 0.17f + 0.048f * MathF.Cos(2 * t)),
            CreatureJoint.Neck or CreatureJoint.Ram or CreatureJoint.Bite => new(Yaw: 0.095f * look, Pitch: 0.052f * breath),
            CreatureJoint.Jaw => new(Pitch: -0.07f * MathF.Max(0, -breath)),
            CreatureJoint.Wing or CreatureJoint.HaloWing or CreatureJoint.Shoulder =>
                new(Roll: side * (Flying ? 0.21f * beat : 0.045f * breath)),
            CreatureJoint.Forewing or CreatureJoint.Wrist or CreatureJoint.Fan =>
                new(Roll: side * (Flying ? 0.095f * MathF.Sin(4 * t - 0.7f) : 0.035f * breath)),
            CreatureJoint.Tail or CreatureJoint.Train or CreatureJoint.Trunk or CreatureJoint.Sting =>
                new(Yaw: 0.13f * MathF.Sin(2 * t - 0.65f), Pitch: 0.04f * breath),
            CreatureJoint.TrunkTip or CreatureJoint.Barb => new(Pitch: 0.12f * MathF.Cos(2 * t)),
            CreatureJoint.Plume or CreatureJoint.Pennon or CreatureJoint.Mantle =>
                new(Roll: 0.08f * MathF.Sin(3 * t), Yaw: 0.08f * look),
            CreatureJoint.Pulse => new(Roll: side * 0.12f * breath, Yaw: 0.15f * look),
            _ => default,
        };
    }

    public float Lift => Flying ? 0.053f * MathF.Sin(4 * MathF.Tau * Phase - 0.8f) : 0;

    // Preserve proportions and the size classes. Limit the reach of long weapons and open wings.
    public static float Size(CreatureSize size) => size switch
    {
        CreatureSize.Large => 1.2f,
        CreatureSize.Medium => 1.05f,
        _ => 0.9f,
    };

    public static float Scale(float metresPerUnit, float height, float span) =>
        Math.Min(0.94f / metresPerUnit, Math.Min(1.48f / height, 1.78f / span));
}
