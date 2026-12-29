namespace EternalWars.Core.Domain.Presentation;

/// <summary>Secondary action between main gestures. Each has a preparation and a delayed release.</summary>
public enum Habit
{
    None, ArmLift, BladeCheck, BowHead, Coil, Glance, HeadToss, Hunt, Listen, Reins,
    Scent, Sentry, ShieldSet, ShoulderRoll, Sight, Snarl, Swagger, TailLash, Tide, WingStretch,
}

/// <summary>One idle sample shared by all joints. Phase is a fraction of the creature's own period.</summary>
public readonly record struct CreatureRest : ICreatureMovement
{
    public MotionStyle Style { get; }
    public float Phase { get; }
    public bool Flying { get; init; }

    private readonly float _breath, _sway, _look, _trail, _settle;
    private readonly float _prepare, _accent, _follow, _double;
    private readonly float _stroke, _elbow, _tips, _rise;
    private readonly float _cue, _echo, _lead, _time;

    public CreatureRest(MotionStyle Style, float Phase, bool Flying)
    {
        this.Style = Style;
        this.Phase = Phase;
        this.Flying = Flying;
        // Wrap before sampling so the two ends of an exported loop are bit-identical.
        var t = (Phase - MathF.Floor(Phase)) * MathF.Tau;
        _time = t;
        var breaths = Style.Weight > .78f ? 2 : Style.Energy > 1.14f ? 4 : 3;
        var chest = t * breaths + .26f * MathF.Sin(t);
        _breath = MathF.Sin(chest + .21f * MathF.Sin(chest));
        _sway = MathF.Sin(t + .57f);
        _trail = MathF.Sin(chest - .81f);
        _settle = MathF.Sin(2 * t - .73f);

        // A brief glance to one side and a slower return from the other. The
        // head leads, the chest follows and the load settles last.
        var u = Phase - MathF.Floor(Phase) - Style.Lead;
        var cue = u - .24f - .12f * Style.Weight;
        var length = .067f + .063f * Style.Weight;
        _cue = Window(cue, length, .044f, .144f);
        _echo = Window(cue - .055f, length, .021f, .178f);
        _lead = Style.Lead < .5f ? -1 : 1;
        _look = Window(u + .44f, .059f, .082f, .148f) - .88f * Window(u - .105f, .086f, .14f, .156f);
        _prepare = Window(u + .185f, .064f, .018f, .105f);
        _accent = Window(u + .098f, .098f, .036f, .154f);
        _follow = Window(u + .033f, .096f, .024f, .164f);
        _double = Window(u + .065f, .038f, 0, .057f) + .71f * Window(u - .034f, .045f, 0, .063f);

        // Short power stroke and a slower folding return. The elbow, primaries
        // and body rise each have their own delay relative to the shoulder.
        var rate = Style.Gait switch
        {
            Gait.Flutter => 1.72f,
            Gait.Hover => 1.06f,
            _ => .96f - .43f * Style.Weight,
        };
        var cycles = Math.Clamp(MathF.Round(Style.Period * rate * (Style.Rig?.WingRate ?? 1)), 3, 10);
        var wing = t * cycles + .26f * _sway;
        var beat = wing + .21f * MathF.Sin(wing);
        _stroke = MathF.Sin(beat);
        _elbow = MathF.Sin(beat - .56f);
        _tips = MathF.Sin(beat - 1.07f);
        _rise = MathF.Sin(wing - .54f);
    }

    private static float Window(float phase, float rise, float hold, float fall)
    {
        var t = phase - MathF.Floor(phase);
        var x = Math.Clamp(MathF.Min(t / rise, 1 - (t - rise - hold) / fall), 0, 1);
        return x * x * (3 - 2 * x);
    }

    // Hover above the bind plane. A spirit with no feet can bob even when
    // its movement rules restrict it to ground paths.
    public float Lift => Style.Gait == Gait.Float
        ? .027f + .019f * _settle + .006f * _sway
        : Flying ? .027f + .022f * _rise + .004f * _breath : 0;

    /// <summary>Local angles about the rest pivot. Offset separates siblings on a shared motion channel.</summary>
    public JointAngles Rotation(CreatureJoint joint, float side, float offset = 0)
    {
        var a = joint switch
        {
            CreatureJoint.Spine => Torso(),
            CreatureJoint.Rider => new JointAngles(.014f * _sway, .064f * _look, .025f * _breath - .042f * _follow),
            CreatureJoint.Gaze or CreatureJoint.Skull or CreatureJoint.Neck or CreatureJoint.Ram or
                CreatureJoint.Bite or CreatureJoint.Rein or CreatureJoint.Jaw => Head(joint, side, offset),
            CreatureJoint.Shoulder or CreatureJoint.Wrist when Style.Gait == Gait.Scuttle => default,
            CreatureJoint.Wing or CreatureJoint.HaloWing or CreatureJoint.Shoulder or CreatureJoint.Forewing or
                CreatureJoint.Wrist or CreatureJoint.Fan or CreatureJoint.Primary => Wing(joint, side),
            CreatureJoint.Tail or CreatureJoint.Train or CreatureJoint.Trunk or CreatureJoint.TrunkTip or
                CreatureJoint.Sting or CreatureJoint.Barb => Tail(joint, side),
            _ => Equipment(joint, side, offset),
        };
        var b = Detail(joint, side, offset);
        var energy = Style.Energy;
        return new((a.Roll + b.Roll) * energy, (a.Yaw + b.Yaw) * energy, (a.Pitch + b.Pitch) * energy);
    }

    private JointAngles Detail(CreatureJoint joint, float side, float offset)
    {
        var habit = Style.Habit;
        var twist = _lead * _cue;
        var flick = _cue - _echo;
        if (Style.Rig is { Tentacles: true } && joint is CreatureJoint.Thigh or CreatureJoint.Pulse)
        {
            var wave = 2 * _time - MathF.PI * offset;
            return new(.15f * MathF.Cos(wave), .18f * side * _echo, .23f * MathF.Sin(wave));
        }
        if (joint is CreatureJoint.Skull or CreatureJoint.Gaze)
        {
            var reach = Style.Rig?.HeadTravel ?? 1;
            var ripple = offset == 0 ? 0 : .092f * MathF.Sin(2 * _time - 3.4f * offset);
            return habit switch
            {
                Habit.HeadToss => new(.096f * twist, -.145f * twist, .36f * flick),
                Habit.Listen => new(.154f * twist, -.209f * twist, .05f * _echo),
                Habit.Scent => new(.055f * twist, .115f * twist, reach * (.14f * _cue + .13f * flick)),
                Habit.Hunt or Habit.Sight => new(-.07f * twist, .18f * twist + ripple, -.107f * _cue),
                Habit.BladeCheck or Habit.ShieldSet => new(.04f * twist, (habit == Habit.ShieldSet ? .21f : -.21f) * _cue, -.16f * _cue),
                Habit.Sentry or Habit.Glance => new(.031f * twist, twist * (habit == Habit.Sentry ? .18f : .33f), .075f * flick),
                Habit.BowHead or Habit.Reins => new(.047f * twist, .065f * twist, -.188f * _cue),
                Habit.Snarl => new(.07f * twist, .13f * twist + ripple, .125f * _cue),
                _ => new(.042f * twist, .12f * twist + ripple, .094f * flick),
            };
        }
        return joint switch
        {
            CreatureJoint.Spine when Style.Gait is Gait.Crawl or Gait.Scuttle => default,
            CreatureJoint.Spine or CreatureJoint.Rider => habit switch
            {
                Habit.Swagger or Habit.ShoulderRoll => new(.112f * _lead * _echo, -.129f * twist, .086f * flick),
                Habit.BowHead or Habit.Reins or Habit.Hunt => new(0, .05f * twist, -.103f * _echo),
                Habit.Tide or Habit.Coil => new(-.1f * twist, .14f * _lead * _echo, .085f * flick),
                _ => new(.024f * twist, .058f * _lead * _echo, .047f * flick),
            },
            CreatureJoint.Jaw when habit == Habit.Snarl => new(Pitch: -.24f * _echo),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(.048f * twist, -.063f * _lead * _echo, (habit == Habit.HeadToss ? .2f : -.066f) * _echo),
            CreatureJoint.Shield when habit == Habit.ShieldSet => new(-.088f * _echo, .134f * _cue, .224f * _echo),
            CreatureJoint.UpperArm or CreatureJoint.Elbow or CreatureJoint.Fist or CreatureJoint.Throw =>
                new(-.048f * side * _echo, .057f * side * flick, Hand(joint, side, offset)),
            CreatureJoint.Wing or CreatureJoint.HaloWing or CreatureJoint.Shoulder
                when habit == Habit.WingStretch => new(-side * .186f * _cue, side * .14f * _echo),
            CreatureJoint.Tail or CreatureJoint.Train => new(Yaw: (habit == Habit.TailLash ? .44f : .134f) * _lead * flick),
            CreatureJoint.Pennon or CreatureJoint.Plume or CreatureJoint.Mantle =>
                new(.057f * _lead * _echo, -.124f * _lead * flick, -.07f * _echo),
            _ => default,
        };
    }

    private float Hand(CreatureJoint joint, float side, float offset)
    {
        var lift = Style.Habit switch
        {
            Habit.BladeCheck when side > 0 => .31f,
            Habit.ArmLift when side != _lead || joint == CreatureJoint.Throw => .27f,
            Habit.ShoulderRoll => .176f * side,
            _ => .062f,
        };
        var late = joint == CreatureJoint.Elbow || offset < 0;
        return (late ? _echo : _cue) * lift * (Style.Rig?.ArmTravel ?? 1);
    }

    private JointAngles Torso()
    {
        // These thoraxes also parent the planted front legs.
        if (Style.Gait is Gait.Crawl or Gait.Scuttle) return default;
        var pitch = Style.Gesture switch
        {
            Gesture.Brace or Gesture.Prowl => -.079f * _accent,
            Gesture.Prayer => -.112f * _follow,
            Gesture.Salute or Gesture.Challenge => .077f * _accent,
            Gesture.Pulse or Gesture.Chant => .064f * (_accent - _prepare),
            Gesture.March => .044f * _double,
            Gesture.Drift => .056f * _settle,
            _ => 0,
        };
        var sway = Style.Gesture is Gesture.Sway or Gesture.Coil ? .074f : .024f;
        var stiffness = 1 - .5f * Style.Weight;
        return new(sway * _sway * stiffness, .044f * _look + .032f * _settle,
            pitch + .044f * stiffness * _breath);
    }

    private JointAngles Head(CreatureJoint joint, float side, float offset)
    {
        var lane = offset == 0 ? side : offset;
        var cue = _accent + MathF.Abs(lane) * (_follow - _accent) * .68f;
        var scan = _look + lane * .5f * _settle;
        var turn = Style.Gesture switch
        {
            Gesture.Scan => .25f * scan + .11f * _double,
            Gesture.Aim or Gesture.Prayer => .124f * scan * (1 - cue),
            Gesture.Preen => .162f * scan + .41f * cue,
            Gesture.Twitch => .18f * scan - .19f * _double,
            Gesture.Watch => .205f * scan,
            _ => .16f * scan,
        };
        var nod = Style.Gesture switch
        {
            // The mammoth needs less neck travel to reach the ground with its trunk.
            Gesture.Graze => -(.34f - .224f * Style.Weight * Style.Weight) * cue - .042f * _double,
            Gesture.Sniff => -.136f * cue + .085f * _double,
            Gesture.Roar => .186f * cue - .085f * _prepare,
            Gesture.Challenge => .104f * cue - .091f * _prepare,
            Gesture.Preen => -.163f * cue,
            Gesture.Prayer => -.17f * cue,
            Gesture.Chant or Gesture.Pulse => .127f * cue,
            Gesture.Prowl or Gesture.Aim => -.077f * cue,
            Gesture.Coil => .116f * _settle - .074f * cue,
            _ => .05f * (_prepare - cue),
        };
        return joint switch
        {
            CreatureJoint.Jaw => new(Pitch: -Mouth(cue)),
            // The hovering armillary creatures pivot the inner ring around their eye.
            CreatureJoint.Neck when Style.Gait == Gait.Hover =>
                new(.46f * _sway + .11f * _breath, .16f * _look, .22f * _settle),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(.022f * lane * _breath, .46f * turn + .05f * lane * _sway,
                    (nod * .71f + .045f * _breath) * (Style.Rig?.HeadTravel ?? 1)),
            CreatureJoint.Gaze => new(.024f * _settle, .63f * turn, .063f * _trail),
            _ => new(.037f * _sway, turn, nod - .032f * _trail),
        };
    }

    private float Mouth(float cue) => Style.Gesture switch
    {
        Gesture.Roar => .314f * cue + .052f * _follow,
        Gesture.Sniff or Gesture.Graze => .086f * _double,
        Gesture.Challenge or Gesture.Chant => .128f * cue,
        _ => .039f * Math.Max(0, -_breath),
    };

    private JointAngles Wing(CreatureJoint joint, float side)
    {
        var spread = Style.Gesture switch
        {
            Gesture.Ruffle => .15f * _double + .108f * _follow,
            Gesture.Preen => side > 0 ? .19f * _accent : .036f * _follow,
            Gesture.Hover => .062f * _accent,
            _ => .024f * _prepare,
        };
        var amplitude = Style.Gait == Gait.Flutter ? .37f : .256f - .09f * Style.Weight;
        var root = Flying ? amplitude * _stroke : .047f * _breath;
        var mid = Flying ? .12f * _elbow : .035f * _trail;
        var tip = Flying ? .109f * _tips : .028f * _settle;
        return joint switch
        {
            CreatureJoint.Primary => new(Pitch: side * (.86f * tip + .074f * _follow)),
            CreatureJoint.Fan => new(side * tip, side * .058f * _trail, .63f * tip),
            CreatureJoint.Forewing or CreatureJoint.Wrist => new(side * (mid + .34f * spread), -side * mid),
            _ => new(side * (root - spread), side * .047f * _settle),
        };
    }

    private JointAngles Tail(CreatureJoint joint, float side)
    {
        var flick = _accent - _follow;
        var lash = Style.Gesture == Gesture.Sting ? .33f * _accent : .076f * _breath;
        return joint switch
        {
            CreatureJoint.Sting => new(Yaw: .16f * _settle, Pitch: lash - .088f * _prepare),
            CreatureJoint.Barb => new(Pitch: -.64f * lash + .21f * _follow),
            CreatureJoint.Trunk => new(Yaw: .167f * _sway, Pitch: .112f * _breath + .19f * _accent),
            CreatureJoint.TrunkTip => new(Yaw: .122f * _settle, Pitch: .156f * _trail + .23f * _follow),
            CreatureJoint.Train when Style.Gait == Gait.Slither => new(Yaw: .079f * _trail),
            CreatureJoint.Train => new(Yaw: .103f * _trail + .031f * side * _breath, Pitch: .039f * _settle),
            _ when Style.Gait == Gait.Slither => new(Yaw: .035f * _sway),
            _ => new(Yaw: .125f * _settle + .18f * flick, Pitch: .034f * _trail),
        };
    }

    private JointAngles Equipment(CreatureJoint joint, float side, float offset)
    {
        // Move two-handed grips with the spine. Rotating a haft independently
        // would pull the support hand off the weapon.
        var gesture = Style.Gesture;
        var raise = gesture switch
        {
            Gesture.Salute => .24f * _accent,
            Gesture.Challenge => .17f * _accent - .07f * _prepare,
            Gesture.March => .086f * _double,
            Gesture.Twitch => .088f * _double,
            Gesture.Sway => .064f * _settle,
            _ => 0,
        };
        var cast = gesture is Gesture.Prayer or Gesture.Chant or Gesture.Pulse ? .166f * _accent : .042f * _trail;
        return joint switch
        {
            CreatureJoint.UpperArm or CreatureJoint.Fist =>
                new(.028f * side * _trail, .036f * offset * _sway, raise + .033f * _breath),
            CreatureJoint.Elbow => new(Pitch: .042f * _trail + .43f * raise),
            CreatureJoint.Shield => new(Pitch: .029f * _trail + (gesture == Gesture.Brace ? .19f * _accent : 0)),
            CreatureJoint.Cast or CreatureJoint.Prayer => new(.047f * side * _settle, .038f * _look, cast),
            CreatureJoint.Censer => new(.083f * _sway, .056f * _trail, -.114f * _settle - .75f * cast),
            CreatureJoint.Pennon or CreatureJoint.Mantle or CreatureJoint.Plume =>
                new(.047f * _settle, .063f * _trail, .055f * _sway - .046f * _follow),
            CreatureJoint.Pulse => new(.102f * side * _breath, .125f * _settle, .089f * _trail + cast),
            _ => default,
        };
    }
}
