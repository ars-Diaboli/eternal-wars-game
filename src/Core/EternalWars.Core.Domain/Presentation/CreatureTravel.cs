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
        _phase = MathF.Tau * (cycles * (flying ? progress : Advance) + .13f * style.Lead);
        _wave = MathF.Sin(_phase);
        // A quick downstroke and a longer folded recovery. Airborne spiders tuck their legs instead.
        _beat = _wave - .16f * MathF.Sin(2 * _phase);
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
        return Math.Clamp(rate * seconds * style.Energy, .85f, 4);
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
        return Math.Clamp(distance / (length * (.82f + .36f * style.Weight)), .64f, limit);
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
        var fold = Math.Max(0, MathF.Cos(_phase));
        var swing = side * stroke;
        return joint switch
        {
            CreatureJoint.Shoulder => new(swing * (.22f - .61f * flap), swing * .11f * fold),
            CreatureJoint.Wrist => new(swing * (.18f * fold - .23f * MathF.Sin(_phase - .67f))),
            CreatureJoint.Wing or CreatureJoint.HaloWing => new(swing * (.23f - .51f * flap), swing * .13f * fold),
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
        var angle = _phase - .58f * offset;
        var step = _strength * side * MathF.Sin(angle);
        var raise = _strength * Math.Max(0, side * MathF.Cos(angle));
        return joint switch
        {
            CreatureJoint.Shoulder => new(-side * (.21f * raise + .18f * _glide), side * .28f * step),
            CreatureJoint.Wrist => new(side * (.12f * raise + .32f * _glide), Pitch: -.14f * step),
            CreatureJoint.Toe => new(Pitch: -.24f * raise - .29f * _glide),
            CreatureJoint.Thigh or CreatureJoint.Haunch => new(Pitch: .38f * step + .18f * raise),
            _ => new(Pitch: -.42f * raise),
        };
    }

    private JointAngles Legs(CreatureJoint joint, float side, float offset)
    {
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
            return new(Pitch: _glide * (tuck + .048f * side * _wave));
        }

        var gait = _style.Gait;
        var rear = joint is CreatureJoint.Haunch or CreatureJoint.Hock;
        var angle = _phase - .54f * offset;
        if (gait is Gait.Gallop or Gait.Bound)
        {
            // Gather the hind feet together, then reach with the leading forefoot.
            angle += (rear ? 2.67f : 0) + side * (gait == Gait.Bound ? .14f : .45f);
        }
        else
        {
            if (side < 0) angle += MathF.PI;
            if (rear) angle += MathF.PI;
        }
        var reach = gait switch
        {
            Gait.Crawl or Gait.Lumber => .32f,
            Gait.Prowl => .41f,
            Gait.Run or Gait.Gallop or Gait.Bound => .57f,
            _ => .46f,
        };
        var swing = _strength * reach * MathF.Sin(angle);
        // Bend on the return only. During support the shin tracks the thigh and
        // the foot rolls back against the leg to present its sole to the ground.
        var passing = Math.Max(0, MathF.Cos(angle));
        var bend = _strength * reach * passing * passing;
        return joint switch
        {
            CreatureJoint.Thigh => new(Pitch: swing + .72f * bend),
            CreatureJoint.Shin => new(Pitch: -1.35f * bend),
            CreatureJoint.Foreleg or CreatureJoint.Talon => new(Pitch: swing + .46f * bend),
            CreatureJoint.Haunch => new(Pitch: swing - .39f * bend),
            CreatureJoint.Hock => new(Pitch: .82f * bend),
            _ => new(Pitch: -.66f * swing - .43f * bend),
        };
    }

    private JointAngles Balance(CreatureJoint joint, float side, float offset)
    {
        var flow = _style.Gait == Gait.Slither;
        var turn = _strength * _wave;
        var swing = _strength * MathF.Sin(_phase - .38f * offset - .44f);
        var bank = .045f * _strength * MathF.Cos(_phase);
        var lean = _strength * (.038f + .035f * _style.Weight);
        return joint switch
        {
            CreatureJoint.Body => new(bank * .55f, turn * (flow ? .21f : .069f), -.081f * _glide),
            CreatureJoint.Spine => new(-bank, -.15f * swing, -lean + .03f * swing),
            CreatureJoint.Rider => new(-bank, -.066f * swing, -lean + .055f * _strength * MathF.Sin(2 * _phase - .67f)),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Ram =>
                new(-bank, -.085f * swing, .062f * swing + .047f * _glide),
            CreatureJoint.Skull or CreatureJoint.Gaze => new(Yaw: .053f * swing, Pitch: lean - .041f * swing),
            CreatureJoint.Jaw => new(Pitch: -.06f * Math.Max(0, -swing)),
            CreatureJoint.Tail or CreatureJoint.Train => new(Yaw: (flow ? .36f : .22f) * _strength * MathF.Sin(_phase - .92f - offset),
                Pitch: .088f * swing - .096f * _glide),
            CreatureJoint.Sting or CreatureJoint.Trunk or CreatureJoint.TrunkTip or CreatureJoint.Barb =>
                new(Yaw: -.11f * swing, Pitch: -.19f * _strength * MathF.Sin(_phase - 1.32f - offset)),
            CreatureJoint.Plume or CreatureJoint.Pennon or CreatureJoint.Mantle =>
                new(bank, -.14f * swing, -.18f * _strength - .11f * _glide + .069f * swing),
            CreatureJoint.UpperArm or CreatureJoint.Fist or CreatureJoint.Shield =>
                new(Pitch: -.31f * side * turn - .13f * _glide),
            CreatureJoint.Elbow => new(Pitch: .073f * _strength + .091f * side * swing),
            CreatureJoint.Pulse => new(side * .22f * swing, .16f * turn),
            CreatureJoint.Censer or CreatureJoint.Relic => new(Pitch: .16f * swing),
            CreatureJoint.Lance or CreatureJoint.Joust or CreatureJoint.Couch or CreatureJoint.Pike
                or CreatureJoint.Greatsword or CreatureJoint.Polearm => new(Pitch: -.069f * swing),
            _ => default,
        };
    }
}
