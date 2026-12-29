namespace EternalWars.Core.Domain.Presentation;

/// <summary>A short impulse, then a smaller counter-motion. A defeated creature loses support
/// before the upper body drops. The plate and stack position remain untouched.</summary>
public readonly record struct CreatureReaction : ICreatureMovement
{
    private readonly MotionStyle _style;
    private readonly float _shock, _lag, _sink, _drop, _trail;

    public CreatureReaction(MotionStyle style, float progress, bool fatal)
    {
        _style = style;
        if (progress <= 0 || (!fatal && progress >= 1)) return;
        var mass = style.Weight;
        var peak = .125f + .142f * mass + .056f * style.Lead;
        _shock = Pulse(progress, peak) * (1.22f - .54f * mass) * (.84f + .16f * style.Energy);
        _lag = Pulse(progress, peak + .18f);
        _trail = Pulse(progress, peak + .29f + .078f * mass);
        if (!fatal) return;

        _sink = Ease(progress / (.48f + .17f * mass));
        var t = (progress - .15f) / .77f;
        _drop = Ease(t * Math.Max(0, t)) - .035f * Ease((progress - .92f) / .08f);
    }

    private static float Ease(float t) => StepEasing.Smooth(Math.Clamp(t, 0, 1));

    private static float Pulse(float t, float peak)
    {
        if (t <= peak) return Ease(t / peak);
        var u = (t - peak) / (1 - peak);
        return 1 - 1.12f * Ease(u / .71f) + .12f * Ease((u - .71f) / .29f);
    }

    private bool Beast => _style.Rig is { Quadruped: true } || _style.Gait is Gait.Gallop or Gait.Bound or Gait.Trot or Gait.Crawl
        or Gait.Prowl or Gait.Scuttle or Gait.Slither;
    private bool Air => _style.Gait is Gait.Float or Gait.Hover or Gait.Soar or Gait.Flutter;
    public float Reach => -.105f * _shock - .16f * _drop;
    public float Lift => -.013f * _lag - (Air ? .12f : .07f) * _sink - (Beast ? .065f : .09f) * _drop;

    public JointAngles Rotation(CreatureJoint joint, float side, float offset = 0)
    {
        var sign = _style.Lead < .5f ? -1 : 1;
        var force = _shock + (_lag - _shock) * (.54f + .25f * offset);
        var buckle = (.77f + .17f * side * sign) * _sink + .13f * _lag;
        var drag = _trail * (_style.Rig?.HeadTravel ?? 1);
        var a = new CreaturePose(Fall: _sink, Flinch: force).Rotation(joint, side);
        return joint switch
        {
            // Heavy animals roll onto a flank. Wings lose lift on one side,
            // while bipeds buckle at the knees before the torso hits the floor.
            CreatureJoint.Body => new(sign * (.032f * _shock + (Beast ? 1.08f : Air ? .85f : .26f) * _drop),
                sign * (.13f * _shock + .19f * _sink), .076f * _shock + (Beast ? .13f : Air ? .93f : 1.64f) * _drop),
            CreatureJoint.Spine => new(sign * .07f * _lag, sign * .15f * _shock, .18f * _shock - .37f * _sink + .18f * _drop),
            CreatureJoint.Neck or CreatureJoint.Bite or CreatureJoint.Skull =>
                new(sign * .06f * _lag, .13f * force * (side - sign), .24f * drag - .084f * _shock - .26f * _drop),
            CreatureJoint.Jaw => new(Pitch: -.28f * _trail - .18f * _drop),
            CreatureJoint.Thigh when _style.Rig is { Tentacles: true } => new(side * force * .33f, Pitch: .39f * drag),
            CreatureJoint.Thigh => new(Pitch: .49f * buckle + (side * .17f - .35f) * _drop),
            CreatureJoint.Shin => new(Pitch: -1.02f * buckle),
            CreatureJoint.Hoof => new(Pitch: .53f * buckle),
            CreatureJoint.Foreleg or CreatureJoint.Talon => new(Pitch: .32f * buckle - .18f * _trail),
            CreatureJoint.Haunch => new(Pitch: -.38f * buckle),
            CreatureJoint.Hock => new(Pitch: .67f * buckle),
            CreatureJoint.Rider => new(sign * .13f * _lag, sign * .18f * _trail, .21f * _lag - .64f * _drop),
            CreatureJoint.Tail or CreatureJoint.Train or CreatureJoint.Sting =>
                new(Yaw: sign * .28f * _trail, Pitch: -.19f * force - .23f * _drop),
            CreatureJoint.Mantle or CreatureJoint.Plume or CreatureJoint.Pennon =>
                new(Yaw: sign * .17f * _trail, Pitch: -.21f * _trail + .26f * _drop),
            CreatureJoint.Wing or CreatureJoint.Fan or CreatureJoint.Shoulder =>
                a with { Roll = a.Roll - side * .21f * _lag },
            CreatureJoint.UpperArm or CreatureJoint.Fist or CreatureJoint.Cast =>
                a with { Roll = side * (.14f * force + .32f * _sink) },
            _ => a,
        };
    }
}
