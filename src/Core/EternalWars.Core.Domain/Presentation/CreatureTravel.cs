namespace EternalWars.Core.Domain.Presentation;

/// <summary>One travel sample. Advance is a fraction of the path, Lift and Sway are in world units.</summary>
public readonly record struct CreatureTravel : ICreatureMovement
{
    private readonly MotionStyle _style;
    private readonly float _phase;
    private readonly float _wave;
    private readonly float _strength;
    private readonly float _glide;
    private readonly float _beat;
    private readonly FootPose _left, _right;
    private readonly float _plant;
    private readonly float _fold;

    public float Advance { get; }
    public float Lift { get; }
    public float Sway { get; }

    public CreatureTravel(MotionStyle style, float progress, float distance, float seconds, bool flying)
    {
        _style = style;
        Advance = PathFraction(progress);
        if (progress is <= 0 or >= 1) return;

        // Blend into motion over the first push and plant before returning to idle.
        // Legs follow distance while wings keep beating even as the body brakes.
        var blend = StepEasing.Smooth(Math.Min(progress, 1 - progress) / .18f);
        _strength = blend * (.65f + .35f * style.Energy);
        _glide = flying ? blend : 0;
        var gait = style.Gait;
        var cycles = flying ? WingCycles(gait, seconds, style) : Strides(gait, distance, seconds, style);
        var lead = style.Lead < .5f ? 0 : .5f;
        _phase = MathF.Tau * (cycles * (flying ? progress : Advance) + .13f * style.Lead + lead);
        _wave = MathF.Sin(_phase);
        // A quick downstroke and a longer folded recovery. Airborne spiders tuck their legs instead.
        var power = _phase + (.28f - .12f * style.Weight) * MathF.Sin(_phase);
        _beat = MathF.Sin(power);
        _fold = Math.Max(0, -MathF.Cos(power - .24f));
        var heave = .5f - .5f * MathF.Sin(_phase - .86f);
        Lift = flying
            ? BattleMotion.Flight(distance, progress) + _strength * .024f * heave
            : _strength * Bounce(gait, heave, _wave, style.Weight);
        var sway = gait switch
        {
            Gait.Slither => .068f,
            Gait.Lumber => .033f,
            Gait.Run or Gait.Trot or Gait.Scuttle => .012f,
            _ => .021f,
        };
        Sway = _strength * sway * MathF.Cos(_phase - .18f);
        if (!flying && style.Rig is { HasFeet: true } rig)
        {
            _plant = blend;
            var run = gait == Gait.Run;
            var duty = run ? .39f : .52f + .07f * style.Weight;
            var length = Math.Min(distance / cycles, rig.Reach * (run ? 1.23f : .84f));
            var cycle = _phase / MathF.Tau + duty / 2 + .5f;
            // Lower the hips at double support. Limit the reach before solving either
            // knee, so a short leg doesn't snap straight at the end of the step.
            var contact = MathF.Sin(_phase);
            var reach = Math.Min(rig.Left.Length, rig.Right.Length);
            var slack = Math.Min(rig.Left.Slack, rig.Right.Slack);
            var sink = .14f * length * length * duty * duty / reach;
            // Compress under load, then let the push-off extend the knee without
            // hitting full extension. Short runners have less clearance to spare.
            var bob = run ? -.024f * (1 - contact * contact) : 0;
            var lift = Math.Min(.012f, slack - (run ? .019f : .009f)) + bob - sink * contact * contact;
            Lift = blend * lift;
            _left = Step(rig.Left, cycle + .5f, duty, length, lift, run, blend);
            _right = Step(rig.Right, cycle, duty, length, lift, run, blend);
        }
    }

    private static FootPose Step(MotionRig.Leg leg, float phase, float duty, float stride, float lift, bool run, float blend)
    {
        var u = phase - MathF.Floor(phase);
        var x = stride * (duty * .5f - u);
        var up = 0f;
        var roll = 0f;
        if (u > duty)
        {
            // A cubic return matches the backward velocity at both contacts.
            var t = (u - duty) / (1 - duty);
            x += stride * StepEasing.Smooth(t);
            var arch = 16 * t * t * (1 - t) * (1 - t);
            up = leg.Length * (run ? .32f : .16f) * arch * (1.35f - .7f * t);
            roll = arch * (1.4f * t - .87f) * (run ? 1.6f : 1);
        }
        return leg.Place(x, lift - up, roll, blend);
    }

    // Accelerate into a steady run. The two short parabolas meet the straight
    // segment at the same velocity, so the support foot doesn't jerk at either join.
    private static float PathFraction(float t)
    {
        const float ramp = .16f;
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        if (t < ramp) return t * t / (2 * ramp * (1 - ramp));
        if (t > 1 - ramp) return 1 - (1 - t) * (1 - t) / (2 * ramp * (1 - ramp));
        return (t - ramp * .5f) / (1 - ramp);
    }

    private static float WingCycles(Gait gait, float seconds, MotionStyle style)
    {
        var rate = gait switch
        {
            Gait.Flutter => 6.6f,
            Gait.Hover or Gait.Float => 1.8f,
            _ => 3.8f - 1.35f * style.Weight,
        };
        return Math.Clamp(rate * seconds * style.Energy * (style.Rig?.WingRate ?? 1), .85f, 4);
    }

    private static float Strides(Gait gait, float distance, float seconds, MotionStyle style)
    {
        var length = gait switch
        {
            Gait.Gallop or Gait.Bound => 1.48f,
            Gait.Trot or Gait.Slither or Gait.Float => 1.16f,
            Gait.Lumber => .94f,
            Gait.Crawl => .63f,
            Gait.Scuttle => .44f,
            _ => .70f,
        };
        // Long, fast combat moves compress many strides into a few tenths of a second.
        // Bound the cadence so the legs still read at the reduced animation sampling rate.
        var cadence = 5.25f + style.Energy - 2 * style.Weight;
        var limit = Math.Clamp(seconds * cadence, 1, 3.5f);
        var reach = style.Rig?.Reach ?? 1;
        return Math.Clamp(distance / (length * reach * (.82f + .36f * style.Weight)), .64f, limit);
    }

    private static float Bounce(Gait gait, float heave, float wave, float weight)
    {
        // Galloping has one suspension per cycle. Alternating feet have two passes.
        var passing = 1 - wave * wave;
        return gait switch
        {
            Gait.Float or Gait.Hover => .048f * heave,
            Gait.Gallop or Gait.Bound => .043f * passing * Math.Max(0, .5f - wave),
            Gait.Run or Gait.Trot => .031f * wave * wave,
            Gait.Crawl or Gait.Scuttle => .011f * passing,
            Gait.Slither => 0,
            _ => (.016f - .006f * weight) * passing,
        };
    }

    public JointAngles Rotation(CreatureJoint joint, float side, float offset = 0)
    {
        if (_strength == 0) return default;
        var gait = _style.Gait;
        if (gait == Gait.Scuttle && joint is CreatureJoint.Shoulder or CreatureJoint.Wrist or CreatureJoint.Toe
            or CreatureJoint.Thigh or CreatureJoint.Shin or CreatureJoint.Haunch or CreatureJoint.Hock)
            return Scuttle(joint, side, offset);
        return joint switch
        {
            CreatureJoint.Shoulder or CreatureJoint.Wrist or CreatureJoint.Wing or CreatureJoint.HaloWing
                or CreatureJoint.Forewing or CreatureJoint.Unfurl or CreatureJoint.Fan or CreatureJoint.Primary
                => Wings(joint, side, offset),
            CreatureJoint.Thigh or CreatureJoint.Shin or CreatureJoint.Hoof or CreatureJoint.HindLeg
                or CreatureJoint.Haunch or CreatureJoint.Foreleg or CreatureJoint.Hock or CreatureJoint.Talon
                or CreatureJoint.Toe => Legs(joint, side, offset),
            _ => Balance(joint, side, offset),
        };
    }

    private JointAngles Wings(CreatureJoint joint, float side, float offset)
    {
        var stroke = _strength * (_glide > 0 ? 1 : .11f);
        var flap = offset == 0 ? _beat : MathF.Sin(_phase - offset * .32f);
        var fold = _fold;
        var swing = side * stroke;
        return joint switch
        {
            CreatureJoint.Shoulder => new(swing * (.24f - .57f * flap), swing * (.22f * fold - .08f * flap)),
            CreatureJoint.Wrist => new(swing * (.21f * fold - .27f * MathF.Sin(_phase - .67f)), -swing * .24f * fold),
            CreatureJoint.Wing or CreatureJoint.HaloWing => new(swing * (.25f - .54f * flap), swing * .23f * fold),
            CreatureJoint.Unfurl => new(Yaw: side * _glide * (.91f - .20f * fold)),
            CreatureJoint.Forewing => new(swing * (.23f + .17f * fold - .12f * MathF.Sin(_phase - .54f)),
                swing * (.32f * flap - .31f), stroke * .11f * fold),
            CreatureJoint.Fan => new(swing * (.24f * fold - .19f * MathF.Sin(_phase - .96f)),
                Pitch: stroke * .24f * MathF.Sin(_phase - .72f)),
            // Primary side is distance along the fan, not the bird's left or right.
            _ => new(Pitch: stroke * side * .15f * MathF.Sin(_phase - 1.14f - .23f * side)),
        };
    }

    private JointAngles Scuttle(CreatureJoint joint, float side, float offset)
    {
        // The leg chains already alternate sides in the rig. The trailing pairs
        // follow a little later. Spiders also use the flight path to clear obstacles.
        var angle = _phase - .79f * offset;
        var step = _strength * side * MathF.Sin(angle);
        var arc = Math.Max(0, side * MathF.Cos(angle));
        var raise = _strength * arc * arc;
        // The labels encode gait parity. Recover the physical side for splayed legs.
        var flank = side * (((int)MathF.Round((offset + 1) * 1.5f) & 1) == 0 ? -1 : 1);
        return joint switch
        {
            CreatureJoint.Shoulder => new(-flank * (.18f * raise + .15f * _glide), flank * .24f * step),
            CreatureJoint.Wrist => new(flank * (.11f * raise + .28f * _glide), Pitch: -.09f * step),
            CreatureJoint.Toe => new(Pitch: -.24f * raise - .29f * _glide),
            CreatureJoint.Thigh or CreatureJoint.Haunch => new(Pitch: .38f * step + .18f * raise),
            _ => new(Pitch: -.42f * raise),
        };
    }

    private JointAngles Legs(CreatureJoint joint, float side, float offset)
    {
        if (_plant > 0 && joint is CreatureJoint.Thigh or CreatureJoint.Shin or CreatureJoint.Hoof)
            return (side < 0 ? _left : _right).Rotation(joint);
        if (_style.Rig is { Tentacles: true })
            return new(side * .18f * _strength * MathF.Cos(_phase - 2 * offset),
                Pitch: _strength * (-.35f + .22f * MathF.Sin(_phase - 3 * offset)));
        if (_glide > 0)
        {
            var tuck = joint switch
            {
                CreatureJoint.Talon or CreatureJoint.Haunch or CreatureJoint.HindLeg => -.64f,
                CreatureJoint.Foreleg => -.43f,
                CreatureJoint.Hock or CreatureJoint.Toe => .48f,
                CreatureJoint.Shin => -.44f,
                _ => -.16f + .09f * side,
            };
            var fold = MathF.Sin(_phase - .81f - .36f * side);
            var trail = offset < 0 ? -.14f : .06f;
            return new(.052f * side * _glide, Pitch: _glide * (tuck + trail + .082f * fold));
        }

        var gait = _style.Gait;
        var rear = joint is CreatureJoint.Haunch or CreatureJoint.Hock || joint == CreatureJoint.Hoof && offset < 0;
        var angle = _phase - .54f * offset;
        if (gait is Gait.Gallop or Gait.Bound)
        {
            // Gather the hind feet together, then reach with the leading forefoot.
            var lead = _style.Lead < .5f ? side : -side;
            angle += (rear ? 2.55f + .46f * _style.Weight : 0) + lead * (gait == Gait.Bound ? .19f : .47f);
        }
        else
        {
            if (side < 0) angle += MathF.PI;
            if (rear) angle += gait is Gait.Prowl or Gait.Crawl ? 1.71f : MathF.PI;
        }
        var reach = gait switch
        {
            Gait.Crawl or Gait.Lumber => .32f,
            Gait.Prowl => .41f,
            Gait.Run or Gait.Gallop or Gait.Bound => .57f,
            _ => .46f,
        };
        var swing = _strength * reach * (MathF.Sin(angle) + .092f * MathF.Sin(2 * angle));
        // Bend on the return only. During support the shin tracks the thigh and
        // the foot rolls back against the leg to present its sole to the ground.
        var passing = Math.Max(0, MathF.Cos(angle));
        var bend = _strength * reach * passing * passing;
        return joint switch
        {
            CreatureJoint.Thigh => new(Pitch: swing + .72f * bend),
            CreatureJoint.Shin => new(Pitch: -1.35f * bend),
            CreatureJoint.Hoof when _style.Rig is { Quadruped: true } && offset == 0 =>
                new(Pitch: -.17f * swing - 1.19f * bend),
            CreatureJoint.Foreleg or CreatureJoint.Talon => new(Pitch: swing + .46f * bend),
            CreatureJoint.Haunch => new(Pitch: swing - .54f * bend),
            CreatureJoint.Hock => new(Pitch: 1.07f * bend - .14f * swing),
            _ => new(Pitch: -.66f * swing - .43f * bend),
        };
    }

    private JointAngles Balance(CreatureJoint joint, float side, float offset)
    {
        var flow = _style.Gait == Gait.Slither;
        var rig = _style.Rig;
        var turn = _strength * _wave;
        var swing = _strength * MathF.Sin(_phase - .38f * offset - .44f);
        var bank = .045f * _strength * MathF.Cos(_phase);
        var lean = _strength * (_style.Gait == Gait.Run ? .17f : .042f + .032f * _style.Weight);
        var head = rig?.HeadTravel ?? 1;
        var arms = rig?.ArmTravel ?? 1;
        var stride = _style.Gait == Gait.Run ? .39f : .24f;
        var back = _style.Gait is Gait.Gallop or Gait.Bound ? .079f * swing : -.081f * _glide;
        return joint switch
        {
            CreatureJoint.Body => new(bank * (_plant > 0 ? .28f : .55f), turn * (flow ? .21f : .055f), back),
            CreatureJoint.Spine => new(-bank, -.15f * swing, -lean + .023f * swing),
            CreatureJoint.Rider => new(-bank, -.066f * swing, -lean - .72f * back + .057f * _strength * MathF.Sin(2 * _phase - .67f)),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(-bank, -.085f * head * swing, head * (.087f * swing + .047f * _glide) - .31f * back),
            CreatureJoint.Skull or CreatureJoint.Gaze => new(Yaw: .067f * swing, Pitch: .76f * lean - head * .047f * swing - .43f * back),
            CreatureJoint.Jaw => new(Pitch: -.06f * Math.Max(0, -swing)),
            CreatureJoint.Tail or CreatureJoint.Train => new(Yaw: (flow ? .36f : .22f) * _strength * MathF.Sin(_phase - .92f - offset),
                Pitch: .088f * swing - .096f * _glide),
            CreatureJoint.Sting or CreatureJoint.Trunk or CreatureJoint.TrunkTip or CreatureJoint.Barb =>
                new(Yaw: -.11f * swing, Pitch: -.19f * _strength * MathF.Sin(_phase - 1.32f - offset)),
            CreatureJoint.Plume or CreatureJoint.Pennon or CreatureJoint.Mantle =>
                new(bank, -.14f * swing, -.18f * _strength - .11f * _glide + .069f * swing),
            CreatureJoint.UpperArm or CreatureJoint.Fist or CreatureJoint.Shield =>
                new(-.053f * side * _strength, -.046f * side * swing,
                    -stride * arms * side * turn - .13f * _glide + .083f * offset * swing),
            CreatureJoint.Elbow => new(Pitch: .28f * stride * _strength - .37f * stride * side * swing),
            CreatureJoint.Sword or CreatureJoint.Cleaver => new(Pitch: .11f * side * swing),
            CreatureJoint.Pulse => new(side * .22f * swing, .16f * turn, .14f * _strength * MathF.Sin(_phase - 2 * offset)),
            CreatureJoint.Censer or CreatureJoint.Relic => new(Pitch: .16f * swing),
            CreatureJoint.Lance or CreatureJoint.Joust or CreatureJoint.Couch => new(Pitch: -.069f * swing),
            _ => default,
        };
    }
}
