namespace EternalWars.Core.Domain.Presentation;

/// <summary>Progress runs from zero to one on each side of the impact or release cue.
/// The queue controls reach and facing. Joint timing stays local to the creature.</summary>
public readonly record struct CreatureAttack(MotionStyle Style, StrikePose Strike, float Progress,
    bool Recovery, bool Ranged) : ICreatureMovement
{
    // Let the string leave the fingers and return to rest while the bow is still level.
    public float Pull => !Ranged ? 0 : Recovery ? 1 - Ease(Math.Min(1, 4 * Progress)) : Ease(Progress);

    public JointAngles Rotation(CreatureJoint joint, float side, float offset = 0)
    {
        if (Recovery ? Progress >= 1 : Progress <= 0) return default;
        return Ranged ? Shoot(joint, side, offset) : Swing(joint, side, offset);
    }

    private JointAngles Swing(CreatureJoint joint, float side, float offset)
    {
        // Lead from the hips. The weighted end of a chain trails on the way out and
        // carries on after impact. Preserve the keyed angles at full wind-up and contact.
        var arc = BattleMotion.Arc(Progress);
        var transfer = arc * (Recovery ? 1 - Progress : -Progress);
        var inertia = 0.65f + 0.6f * Style.Weight;
        var lag = Lag(joint, side, offset) * inertia * transfer;
        var drive = Strike.Drive + lag * (Recovery ? 1 : 1 - Strike.Drive * Strike.Drive);
        var pose = new CreaturePose(Turn: Strike.Turn, Beat: Strike.Stroke, Strike: drive);
        var rotation = pose.Rotation(joint, side);
        // A low guard needs a rising cut. Carry part of it in the forearm to
        // keep the wrist relaxed. The upper and lower Naga blades converge.
        if (joint is CreatureJoint.Elbow or CreatureJoint.Sword)
        {
            var lift = Style.BladeLift;
            var forearm = .36f * lift;
            var pitch = joint == CreatureJoint.Elbow ? forearm : lift - forearm + (offset == -1 ? 2.12f : 0);
            rotation = rotation with { Pitch = rotation.Pitch + pitch * Math.Max(0, drive) };
        }

        // The weapon crosses the centre line as the weight transfers. Heavy blows
        // carry farther into recovery. Trailing cloth reverses after the torso.
        var load = Style.Energy * arc * (Recovery ? -1.65f * inertia * (1 - Progress) : 1);
        JointAngles accent = joint switch
        {
            CreatureJoint.Mantle or CreatureJoint.Pennon or CreatureJoint.Plume =>
                new JointAngles(Roll: 0.09f * transfer, Yaw: -0.15f * load, Pitch: 0.18f * load),
            CreatureJoint.Tail or CreatureJoint.Train => new JointAngles(Yaw: 0.24f * load, Pitch: 0.11f * transfer),
            CreatureJoint.Shield => new JointAngles(Roll: side * 0.19f * load, Yaw: -0.14f * load),
            CreatureJoint.Fan or CreatureJoint.Primary or CreatureJoint.Forewing =>
                new JointAngles(Roll: side * 0.21f * lag, Pitch: -0.17f * load),
            _ => Accent(joint, side, offset, load),
        };
        return Add(rotation, accent);
    }

    // Hands that share a shaft stay fixed relative to it. An offset distinguishes
    // successive pairs of limbs or the outer and inner heads of a neck fan.
    private static float Lag(CreatureJoint joint, float side, float offset) => joint switch
    {
        CreatureJoint.Body or CreatureJoint.Spine or CreatureJoint.Rider => -0.15f,
        CreatureJoint.Neck or CreatureJoint.Bite => 0.10f + 0.14f * Math.Abs(side) + 0.11f * offset,
        CreatureJoint.Skull or CreatureJoint.Jaw => 0.26f + 0.12f * offset,
        CreatureJoint.UpperArm or CreatureJoint.Fist or CreatureJoint.Talon => 0.12f + 0.11f * offset,
        CreatureJoint.Elbow or CreatureJoint.Sting or CreatureJoint.Trunk => 0.28f + 0.12f * offset,
        CreatureJoint.Sword or CreatureJoint.Cleaver or CreatureJoint.Barb or CreatureJoint.TrunkTip => 0.51f,
        CreatureJoint.Fan or CreatureJoint.Primary or CreatureJoint.Forewing => 0.36f,
        CreatureJoint.Greatsword or CreatureJoint.Pike or CreatureJoint.Polearm => 0.29f,
        _ => 0,
    };

    private JointAngles Accent(CreatureJoint joint, float side, float offset, float load) => Style.Attack switch
    {
        AttackForm.Slash or AttackForm.Sweep or AttackForm.Claw or AttackForm.Lash =>
            Cut(joint, side, offset, load),
        AttackForm.Ram or AttackForm.Pounce or AttackForm.Dive or AttackForm.Sting
            or AttackForm.Bite or AttackForm.Breath => Beast(joint, side, offset, load),
        _ => Blow(joint, side, load),
    };

    private JointAngles Cut(CreatureJoint joint, float side, float offset, float load)
    {
        var arc = Style.Attack switch
        {
            AttackForm.Sweep => 0.51f,
            AttackForm.Lash => 0.39f,
            AttackForm.Claw => 0.21f,
            _ => 0.32f,
        };
        var sweep = load * arc;
        var spread = side * load * (0.25f + 0.10f * offset);
        return joint switch
        {
            CreatureJoint.Spine => new(Roll: 0.09f * load, Yaw: -0.63f * sweep),
            CreatureJoint.Skull => new(Yaw: 0.35f * sweep),
            CreatureJoint.UpperArm or CreatureJoint.Fist => new(-spread, -sweep, -0.10f * side * load),
            CreatureJoint.Elbow => new(Yaw: 0.15f * side * load, Pitch: 0.13f * load),
            CreatureJoint.Sword or CreatureJoint.Cleaver => new(Roll: -spread, Yaw: 0.72f * sweep),
            CreatureJoint.Greatsword or CreatureJoint.Polearm => new(Roll: 0.28f * load, Yaw: -sweep),
            CreatureJoint.Bite or CreatureJoint.Neck => new(Yaw: (side + 0.4f) * sweep),
            CreatureJoint.Jaw => new(Pitch: -0.16f * Math.Abs(load)),
            _ => default,
        };
    }

    private JointAngles Beast(CreatureJoint joint, float side, float offset, float load)
    {
        var rise = Style.Attack switch
        {
            AttackForm.Ram => -0.16f,
            AttackForm.Dive => 0.24f,
            AttackForm.Pounce => 0.15f,
            AttackForm.Sting => -0.09f,
            _ => 0.08f,
        };
        var lift = load * rise;
        return joint switch
        {
            CreatureJoint.Spine or CreatureJoint.Rider => new(Pitch: 0.45f * lift),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(Yaw: -0.12f * load * (side + offset), Pitch: lift),
            CreatureJoint.Skull => new(Pitch: -0.36f * lift),
            CreatureJoint.Jaw => new(Pitch: -Math.Abs(load) * (Style.Attack == AttackForm.Breath ? 0.25f : 0.13f)),
            CreatureJoint.Foreleg or CreatureJoint.Talon => new(Roll: -side * 0.12f * load, Pitch: -lift),
            CreatureJoint.Wing or CreatureJoint.Shoulder => new(Roll: side * lift),
            CreatureJoint.Sting => new(Yaw: -0.24f * load, Pitch: 0.27f * load),
            CreatureJoint.Barb => new(Yaw: 0.18f * load, Pitch: -0.32f * load),
            CreatureJoint.TrunkTip => new(Yaw: -0.29f * load, Pitch: 0.21f * load),
            _ => default,
        };
    }

    private JointAngles Blow(CreatureJoint joint, float side, float load)
    {
        var overhead = Style.Attack is AttackForm.Crush or AttackForm.Chop;
        var torque = Style.Attack switch
        {
            AttackForm.Thrust => 0.08f,
            AttackForm.Punch => 0.29f,
            AttackForm.Bash => 0.23f,
            AttackForm.Crush => 0.11f,
            _ => 0.17f,
        };
        return joint switch
        {
            CreatureJoint.Spine => new(Yaw: -torque * load, Pitch: (overhead ? 0.15f : -0.05f) * load),
            CreatureJoint.Skull => new(Yaw: torque * load, Pitch: overhead ? -0.11f * load : 0),
            CreatureJoint.UpperArm or CreatureJoint.Fist => new(Roll: -0.13f * side * load,
                Pitch: (overhead ? 0.18f : -0.17f * side) * load),
            CreatureJoint.Sword or CreatureJoint.Polearm or CreatureJoint.Greatsword =>
                new(Yaw: -0.13f * load, Pitch: (overhead ? 0.28f : 0.09f) * load),
            CreatureJoint.Pike or CreatureJoint.Lance => new(Yaw: 0.08f * load, Pitch: -0.15f * load),
            CreatureJoint.Rider => new(Yaw: -0.12f * load, Pitch: 0.13f * load),
            CreatureJoint.Cast or CreatureJoint.Prayer or CreatureJoint.Throw => new(Roll: -side * 0.26f * load),
            CreatureJoint.Gaze or CreatureJoint.Pulse => new(Yaw: 0.23f * side * load),
            _ => default,
        };
    }

    private JointAngles Shoot(CreatureJoint joint, float side, float offset)
    {
        var aim = Recovery ? 1 - Ease(Progress) : Ease(Progress);
        var pose = new CreaturePose(Draw: aim, Pull: Pull);
        // Every accent vanishes at release. The cached full-draw socket must coincide
        // with the animated muzzle even on a shooter with a long chain of ancestors.
        var breath = BattleMotion.Arc(Progress) * Style.Energy;
        var recoil = Recovery ? breath * 1.68f * (1 - Progress) : 0;
        var load = Recovery ? -recoil : breath;
        var lean = Style.Attack switch
        {
            AttackForm.Hurl => 0.23f,
            AttackForm.Gaze => 0.04f,
            AttackForm.Cast => 0.12f,
            AttackForm.Breath => 0.18f,
            _ => 0.08f,
        };
        JointAngles accent = joint switch
        {
            CreatureJoint.Spine or CreatureJoint.Rider => new(Yaw: -lean * load, Pitch: 0.53f * lean * load),
            CreatureJoint.Skull => new(Yaw: lean * load, Pitch: -0.45f * lean * load),
            CreatureJoint.Stock => new(Pitch: 0.13f * recoil),
            CreatureJoint.Bow => new(Pitch: 0.055f * recoil),
            CreatureJoint.DrawArm => new(Roll: -side * 0.15f * recoil),
            CreatureJoint.Throw => new(Roll: -side * 0.29f * load, Pitch: 0.32f * load),
            CreatureJoint.Prayer or CreatureJoint.Cast => new(Roll: -side * 0.18f * load, Pitch: 0.14f * recoil),
            CreatureJoint.Censer => new(Pitch: -0.14f * recoil),
            CreatureJoint.Gaze or CreatureJoint.Pulse => new(Yaw: -0.27f * (side + offset) * load, Pitch: 0.10f * load),
            CreatureJoint.Jaw => new(Pitch: -0.23f * breath),
            CreatureJoint.Neck or CreatureJoint.Bite => new(Pitch: lean * load),
            CreatureJoint.Mantle or CreatureJoint.Pennon => new(Yaw: -0.09f * load, Pitch: 0.15f * recoil),
            _ => default,
        };
        return Add(pose.Rotation(joint, side), accent);
    }

    private static float Ease(float t) => t * t * (3 - 2 * t);

    private static JointAngles Add(JointAngles a, JointAngles b) =>
        new(a.Roll + b.Roll, a.Yaw + b.Yaw, a.Pitch + b.Pitch);
}
