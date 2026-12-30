namespace EternalWars.Core.Domain.Presentation;

/// <summary>Progress runs from zero to one on each side of the impact or release cue.
/// The queue controls contact time. The same sampler drives the live rig and the GLB clips.</summary>
public readonly partial record struct CreatureAttack(MotionStyle Style, StrikePose Strike, float Progress,
    bool Recovery, bool Ranged) : ICreatureMovement
{
    private AttackProfile Action => Style.Action;

    public JointAngles Rotation(CreatureJoint joint, float side, float offset = 0)
    {
        if (Recovery ? Progress >= 1 : Progress <= 0) return default;
        return Ranged ? Shoot(joint, side, offset) : Swing(joint, side, offset);
    }

    private JointAngles Swing(CreatureJoint joint, float side, float offset)
    {
        // Blend the wound and extended shapes directly. Passing through the standing
        // pose between them straightens the elbow and drops low blades mid-swing.
        var lag = Delay(joint, side, offset);
        var peak = Math.Clamp(Action.Windup + lag, .14f, .60f);
        var hold = Math.Clamp(Action.Carry * .48f + lag, 0, .35f);
        var hit = Recovery ? 1 - Ramp(Progress, hold, 1) : Ramp(Progress, peak, 1);
        var load = Recovery ? 0 : Ramp(Progress, 0, peak) * (1 - hit);
        var wound = new CreaturePose(Strike: -1).Rotation(joint, side);
        var target = new CreaturePose(Turn: Strike.Turn, Beat: Strike.Stroke, Strike: hit).Rotation(joint, side);
        var angles = Add(target, Scale(wound, load * Chamber(joint)));
        angles = AlignBlade(joint, offset, hit, angles);

        // A cutting edge continues through the plane of contact. The torso brakes
        // first, then the hands, finally the weapon and trailing cloth.
        var carry = Math.Clamp(Action.Carry + lag, .12f, .58f);
        var path = Recovery ? -Pulse(Progress, carry) * (.28f + Action.Carry) :
            Pulse(Progress, peak + .13f);
        var effort = path * (.70f + .30f * Style.Energy);
        var sweep = Action.Sweep * effort;
        var rise = Action.Rise * effort;
        var line = Body(joint, side, effort, sweep, rise);
        var arc = Limb(joint, side, offset, sweep, rise, effort);
        return Add(angles, Add(line, arc));
    }

    // Lift a low guard early while the elbow folds. The Naga's two blade rows
    // converge from opposite angles. Keep the keyed pitch split at contact.
    private JointAngles AlignBlade(CreatureJoint joint, float offset, float hit, JointAngles angles)
    {
        if (joint is not (CreatureJoint.Elbow or CreatureJoint.Sword)) return angles;
        var lift = Style.BladeLift;
        var forearm = .36f * lift;
        var pitch = joint == CreatureJoint.Elbow ? forearm : lift - forearm + (offset == -1 ? 2.12f : 0);
        var align = Recovery ? hit : Ramp(Progress, .12f + Action.Windup * .3f, 1);
        return angles with { Pitch = angles.Pitch + pitch * align };
    }

    private float Chamber(CreatureJoint joint) => joint switch
    {
        CreatureJoint.Thigh => Style.Rig is { HasFeet: true } ? .36f : .76f,
        CreatureJoint.Shield => Style.Attack == AttackForm.Bash ? .78f : .44f,
        CreatureJoint.Elbow => .58f + .39f * Action.Rise,
        CreatureJoint.Sword => .52f + .58f * Action.Rise,
        CreatureJoint.Pike or CreatureJoint.Joust or CreatureJoint.Couch => .24f,
        CreatureJoint.Fist or CreatureJoint.UpperArm => .68f + .30f * Action.Carry,
        CreatureJoint.Greatsword or CreatureJoint.Polearm => .72f,
        _ => .87f,
    };

    // An offset is the rank along a fan of heads, row of limbs or set of blades.
    private float Delay(CreatureJoint joint, float side, float offset)
    {
        var row = .058f * (offset + side * Action.Sweep);
        return joint switch
        {
            CreatureJoint.Body or CreatureJoint.Spine or CreatureJoint.Haunch => -.081f,
            CreatureJoint.Rider or CreatureJoint.Shoulder or CreatureJoint.Rein => -.045f,
            CreatureJoint.Thigh or CreatureJoint.Hock => -.061f,
            CreatureJoint.UpperArm or CreatureJoint.Fist or CreatureJoint.Talon => row - .036f,
            CreatureJoint.Elbow or CreatureJoint.Foreleg or CreatureJoint.Cast => row + .023f,
            CreatureJoint.Sword or CreatureJoint.Cleaver => row + .066f,
            CreatureJoint.Greatsword or CreatureJoint.Polearm => .052f,
            CreatureJoint.Pike or CreatureJoint.Joust or CreatureJoint.Lance => -.026f,
            CreatureJoint.Neck or CreatureJoint.Bite => .064f * Math.Abs(side) + row - .035f,
            CreatureJoint.Jaw or CreatureJoint.Skull => row + .054f,
            CreatureJoint.Barb or CreatureJoint.TrunkTip => .108f,
            CreatureJoint.Wrist or CreatureJoint.Forewing => .049f,
            CreatureJoint.Primary or CreatureJoint.Fan => .083f + .035f * offset,
            CreatureJoint.Tail or CreatureJoint.Train or CreatureJoint.Mantle or
                CreatureJoint.Plume or CreatureJoint.Pennon or CreatureJoint.Censer => .117f,
            _ => 0,
        };
    }

    private JointAngles Body(CreatureJoint joint, float side, float effort, float sweep, float rise)
    {
        var mass = .61f + .52f * Style.Weight;
        var brace = (.105f * Math.Abs(effort) + .09f * side * sweep) * mass / (Style.Rig?.Reach ?? 1);
        var coil = Style.Gait == Gait.Slither;
        return joint switch
        {
            CreatureJoint.Body => new(.112f * sweep, -.24f * sweep, .23f * rise),
            CreatureJoint.Spine => new(.19f * sweep, -.63f * sweep, .56f * rise),
            CreatureJoint.Rider => new(-.24f * sweep, -.52f * sweep, .64f * rise),
            CreatureJoint.Skull => new(-.16f * sweep, .54f * sweep, -.45f * rise),
            CreatureJoint.Thigh when Style.Rig is { HasFeet: true } => new(Pitch: brace),
            CreatureJoint.Shin when Style.Rig is { HasFeet: true } => new(Pitch: -2 * brace),
            CreatureJoint.Hoof when Style.Rig is { HasFeet: true } => new(Pitch: brace),
            CreatureJoint.Haunch => new(Pitch: -.13f * effort),
            CreatureJoint.Hock => new(Pitch: .18f * effort),
            CreatureJoint.Mantle or CreatureJoint.Plume or CreatureJoint.Pennon =>
                new(.18f * sweep, .56f * sweep, -.14f * effort - .34f * rise),
            CreatureJoint.Train or CreatureJoint.Tail =>
                new(Yaw: (coil ? 1.14f : .78f) * sweep, Pitch: coil ? 0 : -.14f * effort),
            _ => default,
        };
    }

    private JointAngles Limb(CreatureJoint joint, float side, float offset, float sweep, float rise, float effort)
    {
        var spread = side * (.14f + .07f * offset) * effort;
        var arm = Style.Rig?.ArmTravel ?? 1;
        var hook = Style.Attack is AttackForm.Sweep or AttackForm.Claw or AttackForm.Lash;
        return joint switch
        {
            CreatureJoint.UpperArm or CreatureJoint.Fist => new(-spread * (hook ? 1.72f : 1),
                arm * (-.55f * sweep - spread), arm * (.74f * rise - .55f * spread)),
            CreatureJoint.Elbow => new(.27f * sweep, .68f * spread, .51f * rise + .055f * effort),
            CreatureJoint.Sword or CreatureJoint.Cleaver => new(-spread, .91f * sweep, .69f * rise),
            CreatureJoint.Shield => new(.78f * spread, -.39f * sweep, -.23f * rise),
            CreatureJoint.Greatsword or CreatureJoint.Polearm => new(.76f * sweep, -.89f * sweep, .85f * rise),
            CreatureJoint.Pike or CreatureJoint.Lance or CreatureJoint.Joust or CreatureJoint.Couch =>
                new(.32f * sweep, -.68f * sweep, .54f * rise - .13f * effort),
            CreatureJoint.Arm => new(-spread, -.47f * sweep, .61f * rise),
            CreatureJoint.Bow or CreatureJoint.Stock => new(.91f * sweep, -.82f * sweep, .46f * rise),
            CreatureJoint.DrawArm => new(-spread, -.58f * sweep, .7f * rise),
            CreatureJoint.Cast or CreatureJoint.Prayer or CreatureJoint.Throw =>
                new(-1.38f * spread, -.88f * sweep, .83f * rise),
            CreatureJoint.Relic or CreatureJoint.Censer => new(.63f * sweep, .56f * sweep, -.93f * rise),
            CreatureJoint.Gaze or CreatureJoint.Pulse => new(-spread, -.73f * sweep, .95f * rise),
            _ => Beast(joint, side, offset, sweep, rise, effort),
        };
    }

    private JointAngles Beast(CreatureJoint joint, float side, float offset, float sweep, float rise, float effort)
    {
        var head = Style.Rig?.HeadTravel ?? 1;
        var fan = side * .19f + offset * .11f;
        var flap = side * (Style.Rig?.WingRate ?? 1) * effort;
        return joint switch
        {
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(.22f * sweep, head * (fan * effort - .79f * sweep), head * (rise + fan * sweep)),
            CreatureJoint.Jaw => new(Pitch: -(Style.Attack == AttackForm.Breath ? .30f : .11f) * Math.Abs(effort)),
            CreatureJoint.Foreleg or CreatureJoint.Talon => new(-.17f * flap, -.36f * sweep, -rise - .42f * side * sweep),
            CreatureJoint.Toe => new(Pitch: .14f * effort),
            CreatureJoint.Wing or CreatureJoint.Shoulder or CreatureJoint.HaloWing =>
                new(.17f * flap, -.16f * flap, side * sweep * .36f),
            CreatureJoint.Wrist or CreatureJoint.Forewing or CreatureJoint.Fan =>
                new(-.21f * flap, .13f * flap, -.62f * rise),
            CreatureJoint.Primary => new(Pitch: -.16f * flap),
            CreatureJoint.Sting => new(Yaw: -sweep, Pitch: .31f * effort),
            CreatureJoint.Barb => new(Yaw: .69f * sweep, Pitch: -.41f * effort),
            CreatureJoint.Trunk => new(Yaw: -.81f * sweep, Pitch: .63f * rise),
            CreatureJoint.TrunkTip => new(Yaw: -1.25f * sweep, Pitch: -.84f * rise),
            CreatureJoint.Tusk => new(Pitch: -.52f * rise),
            _ => default,
        };
    }

    private static float Ramp(float t, float start, float end)
    {
        var u = Math.Clamp((t - start) / (end - start), 0, 1);
        return u * u * (3 - 2 * u);
    }

    private static float Pulse(float t, float peak) =>
        t < peak ? Ramp(t, 0, peak) : 1 - Ramp(t, peak, 1);

    private static JointAngles Scale(JointAngles a, float amount) =>
        new(a.Roll * amount, a.Yaw * amount, a.Pitch * amount);

    private static JointAngles Add(JointAngles a, JointAngles b) =>
        new(a.Roll + b.Roll, a.Yaw + b.Yaw, a.Pitch + b.Pitch);
}
