namespace EternalWars.Core.Domain.Presentation;

public readonly partial record struct CreatureAttack
{
    private ReleaseForm Release => Action.Release;
    private bool Bow => Release is ReleaseForm.Bow or ReleaseForm.QuickBow;
    private bool Thrown => Release is ReleaseForm.Axe or ReleaseForm.Spear or ReleaseForm.Boulder or ReleaseForm.Sling;

    // Acquire the bearing before full extension and keep looking downrange through recoil.
    public float Aim => Recovery ? 1 - Ramp(Progress, .15f + Action.Carry * .45f, 1) :
        Ramp(Progress, 0, Thrown ? .86f : .68f);

    // One pull drives the nock translation and the draw elbow. The bow arm stays
    // raised through the string's return, then relaxes after the fingers clear it.
    public float Pull => !Ranged ? 0 : Recovery ? 1 - Ramp(Progress, 0, .25f) :
        Ramp(Progress, Bow ? .14f : 0, Release == ReleaseForm.QuickBow ? .89f : 1);

    // The full-draw socket includes the same 55 mm brace for every shooter.
    public float Reach
    {
        get
        {
            if (!Recovery) return -.055f * Ramp(Progress, 0, 1)
                - (Thrown ? .053f : .012f) * Pulse(Progress, Action.Windup);
            var kick = Release switch
            {
                ReleaseForm.Crossbow => -.033f,
                ReleaseForm.Boulder => .094f,
                ReleaseForm.Wail or ReleaseForm.Spit => .056f,
                _ => Thrown ? .069f : .018f,
            };
            return -.055f * (1 - Ramp(Progress, 0, 1)) + kick * Pulse(Progress, RecoilPeak);
        }
    }

    private float RecoilPeak => Release switch
    {
        ReleaseForm.Crossbow => .11f,
        ReleaseForm.QuickBow or ReleaseForm.Bow => .155f,
        ReleaseForm.Boulder => .34f,
        _ => .10f + .46f * Action.Carry,
    };

    private JointAngles Shoot(CreatureJoint joint, float side, float offset)
    {
        var lag = Delay(joint, side, offset);
        var peak = Math.Clamp(Action.Windup + lag, .19f, .65f);
        var draw = Extension(lag);
        var pose = new CreaturePose(Draw: draw, Pull: Pull);
        var recoil = Recovery ? Pulse(Progress, RecoilPeak + .54f * lag) : 0;
        var load = Recovery ? 0 : Pulse(Progress, peak);
        var path = load - recoil * (.43f + Action.Carry);
        var torque = Release switch
        {
            ReleaseForm.Boulder or ReleaseForm.Sling or ReleaseForm.Axe => 1.10f,
            ReleaseForm.Spear or ReleaseForm.Thunder => .92f,
            ReleaseForm.Bow or ReleaseForm.QuickBow => .48f,
            ReleaseForm.Crossbow or ReleaseForm.Beam => .31f,
            _ => .70f,
        };
        var body = Body(joint, side, path * torque, Action.Sweep * path * torque, Action.Rise * path * torque);
        var accent = Bow || Release == ReleaseForm.Crossbow ? Loose(joint, side, load, recoil) :
            Thrown ? Throw(joint, side, load, recoil) : Channel(joint, side, offset, load, recoil);
        return Add(pose.Rotation(joint, side), Add(body, accent));
    }

    private float Extension(float lag)
    {
        if (Recovery)
        {
            var hold = Bow ? .26f : Release == ReleaseForm.Crossbow ? .19f : Action.Carry * .35f;
            return 1 - Ramp(Progress, Math.Max(0, hold + lag), 1);
        }

        // Bow and stock come up early to sight. Heaved projectiles accelerate
        // later in the stroke and retain a little angular velocity at release.
        if (Bow || Release == ReleaseForm.Crossbow)
            return Ramp(Progress, 0, .56f + Action.Windup * .42f);
        var t = Ramp(Progress, 0, 1);
        return Thrown ? t * (.55f + .45f * Progress) : t;
    }

    private JointAngles Loose(CreatureJoint joint, float side, float load, float recoil)
    {
        // Small counter-roll as the string springs forward. On a crossbow the
        // shoulder takes the impulse and the stock pitches up with both grips.
        var shock = recoil * (.71f + .51f * Style.Weight);
        return joint switch
        {
            CreatureJoint.Stock => new(.13f * Action.Sweep * load, 0, .139f * shock - .052f * load),
            CreatureJoint.Bow => new(.31f * Action.Sweep * load, -.043f * load, -.091f * shock),
            CreatureJoint.DrawArm => new(-side * (.18f * load + .13f * shock), .14f * load, -.07f * shock),
            CreatureJoint.Spine => new(Pitch: (Bow ? .026f : .086f) * shock),
            CreatureJoint.Skull => new(Pitch: -.051f * shock),
            _ => default,
        };
    }

    private JointAngles Throw(CreatureJoint joint, float side, float load, float recoil)
    {
        var path = load - .74f * recoil;
        var plane = Release switch
        {
            ReleaseForm.Sling => new JointAngles(.42f, -.36f, -.11f),
            ReleaseForm.Spear => new JointAngles(.21f, -.19f, -.21f),
            ReleaseForm.Axe => new JointAngles(.34f, -.25f, -.25f),
            _ => new JointAngles(.07f, -.11f, -.18f),
        };
        var hand = side == 0 ? MathF.Sign(Action.Sweep) : side;
        return joint switch
        {
            CreatureJoint.Throw => new(-hand * plane.Roll * path, hand * plane.Yaw * path,
                plane.Pitch * load + .29f * recoil),
            CreatureJoint.UpperArm or CreatureJoint.Fist => new(-side * .26f * path, Pitch: .32f * path),
            CreatureJoint.Shield => new(.19f * side * path, Pitch: .15f * load),
            CreatureJoint.Spine or CreatureJoint.Rider => new(Pitch: .10f * load - .16f * recoil),
            CreatureJoint.Skull => new(Pitch: -.08f * load + .11f * recoil),
            _ => default,
        };
    }

    private JointAngles Channel(CreatureJoint joint, float side, float offset, float load, float recoil)
    {
        var path = load - .67f * recoil;
        var gesture = Release switch
        {
            ReleaseForm.Blessing => new JointAngles(.28f, .09f, .19f),
            ReleaseForm.Conjure => new JointAngles(.42f, -.16f, .16f),
            ReleaseForm.Frost => new JointAngles(.35f, -.24f, -.19f),
            ReleaseForm.Thunder => new JointAngles(.31f, .16f, .32f),
            ReleaseForm.Flame => new JointAngles(.35f, -.17f, -.17f),
            ReleaseForm.Curse => new JointAngles(.17f, .31f, -.18f),
            ReleaseForm.Wail => new JointAngles(.45f, .21f, .28f),
            _ => new JointAngles(.19f, -.08f, -.21f),
        };
        var hand = side == 0 ? MathF.Sign(Action.Sweep) : side;
        var breath = Release == ReleaseForm.Wail ? .39f : Release == ReleaseForm.Spit ? .24f : .10f;
        return joint switch
        {
            CreatureJoint.Throw or CreatureJoint.Cast or CreatureJoint.Prayer =>
                new(-hand * gesture.Roll * path, hand * gesture.Yaw * path, gesture.Pitch * load + .19f * recoil),
            CreatureJoint.Elbow or CreatureJoint.Fist => new(Pitch: -.28f * path),
            CreatureJoint.Relic => new(Yaw: -.38f * Action.Sweep * path, Pitch: .18f * path),
            CreatureJoint.Censer => new(Pitch: -.29f * path),
            CreatureJoint.Shield => new(-.12f * side * path, Pitch: .08f * path),
            CreatureJoint.Gaze or CreatureJoint.Neck => new(Yaw: -.54f * Action.Sweep * path, Pitch: breath * path),
            CreatureJoint.Jaw => new(Pitch: -breath * (load + recoil)),
            CreatureJoint.Pulse => new(.27f * side * path, -.29f * (side + offset) * path, .18f * path),
            CreatureJoint.Thigh when Style.Rig is { Tentacles: true } => Tendril(side, offset),
            CreatureJoint.Wing or CreatureJoint.Forewing => new(-.22f * side * path, .18f * side * path),
            _ => default,
        };
    }

    // The hanging tendrils lag behind the eye. Propagate the pulse along the
    // fringe instead of snapping every tip forward with the trunk of the body.
    private JointAngles Tendril(float side, float offset)
    {
        var lag = .11f * offset * MathF.Sign(Action.Sweep);
        var wave = Recovery ? -.65f * Pulse(Progress, .38f + lag) : Pulse(Progress, .53f + lag);
        return new(.16f * side * wave, -.19f * (side + offset) * wave, .12f * wave);
    }
}
