namespace EternalWars.Core.Domain.Presentation;

/// <summary>One sample for bodies propelled by wings, levitation or coils. Work out the
/// timing once per sample so both wings and every link in a chain see the same impulse.</summary>
internal readonly partial struct TravelPose
{
    private readonly TravelProfile? _profile;
    private readonly float _blend, _drive, _brake, _lead, _bank, _pitch, _head;
    private readonly float _phase, _wave, _follow, _tip, _stroke, _fold;
    internal bool Active => _profile != null;
    internal float Lift { get; }
    internal float Sway { get; }

    internal TravelPose(TravelProfile profile, MotionStyle style, float t, float advance,
        float distance, float seconds, bool flying)
    {
        _profile = profile;
        _head = style.Rig?.HeadTravel ?? 1;
        _blend = Ramp(t / .16f) * Ramp((1 - t) / .20f);
        _drive = Ramp(t / .26f) * Ramp((1 - t) / .35f);
        _brake = Ramp((t - .61f) / .22f) * Ramp((1 - t) / .17f);
        _lead = style.Lead > .5f ? 1 : -1;
        var turn = MathF.Sin(MathF.Tau * advance);
        var altitude = flying ? BattleMotion.Flight(distance, t) : 0;
        switch (profile)
        {
            case WingProfile wing:
                // The first downstroke builds speed. Let the extended wing carry
                // the middle of the flight and open the fan to brake at the end.
                var rate = wing.Rate * (style.Rig?.WingRate ?? 1);
                var cycles = Math.Clamp(seconds * rate, .9f, 5);
                var cruise = Ramp((t - .21f) / .21f) * Ramp((.83f - t) / .20f);
                var glide = wing.Glide * cruise;
                var angle = MathF.Tau * cycles * (t - .09f);
                _phase = angle - .21f * MathF.Cos(angle);
                _stroke = (1 - glide) * wing.Stroke;
                _wave = -_stroke * MathF.Cos(_phase);
                _follow = -_stroke * MathF.Cos(_phase - .64f);
                _tip = -_stroke * MathF.Cos(_phase - 1.18f);
                _fold = (1 - glide) * (.5f - .5f * MathF.Sin(_phase));
                _bank = wing.Bank * (turn + .19f * _follow);
                _pitch = .14f * (1 - _drive) + .13f * _brake - .068f * _drive + .075f * _follow;
                Lift = altitude + _blend * (.017f + .020f * _tip);
                Sway = _blend * wing.Bank * .20f * (.83f * turn - .15f * _tip);
                break;
            case DriftProfile drift:
                // An impulse passes from chest to extremities. The trailing
                // cloth, tendrils or vortex keep moving after the torso brakes.
                var pulses = Math.Clamp(seconds * drift.Rate, .47f, 3.2f);
                var beat = MathF.Tau * (pulses * t + .33f * style.Lead);
                _phase = beat + .23f * MathF.Sin(beat);
                _wave = MathF.Sin(_phase);
                _follow = MathF.Sin(_phase - .91f);
                _tip = MathF.Sin(_phase - 1.81f);
                _bank = drift.Bank * (.58f * turn + .42f * _follow);
                _pitch = drift.Lean * (.42f * _brake - _drive + .16f * _wave);
                var amplitude = flying ? .018f : .032f * (1 - .58f * style.Weight);
                Lift = altitude + _blend * amplitude * (1.11f + _follow);
                if (drift.Form == DriftForm.Eye) Lift += .011f * _blend;
                Sway = _blend * drift.Bank * (.18f * _wave + .10f * turn);
                break;
            case CoilProfile coil:
                // Propagate the bend by distance. Limit rapid reversals on a
                // short combat tween without turning each segment in unison.
                var waves = Math.Min(distance / coil.Wavelength, Math.Max(.66f, seconds * 3.5f));
                _phase = MathF.Tau * advance * waves;
                _wave = MathF.Sin(_phase);
                _follow = MathF.Sin(_phase - coil.Lag);
                _tip = MathF.Sin(_phase - 2 * coil.Lag);
                _blend *= Math.Min(1, distance / .55f);
                Sway = _blend * coil.Sway * _wave;
                break;
        }
    }

    private static float Ramp(float t) => StepEasing.Smooth(Math.Clamp(t, 0, 1));

    internal JointAngles Rotation(CreatureJoint joint, float side, float offset)
    {
        var pose = _profile switch
        {
            WingProfile wing => Flight(wing, joint, side, offset),
            DriftProfile drift => Drift(drift, joint, side, offset),
            CoilProfile coil => Slither(coil, joint, side, offset),
            _ => default,
        };
        return new(_blend * pose.Roll, _blend * pose.Yaw, _blend * pose.Pitch);
    }

    private JointAngles Slither(CoilProfile coil, CreatureJoint joint, float side, float offset)
    {
        // Keep the underside on the floor. All lean happens above the coils.
        // Steer ahead of the lateral shift and counter-turn the head and bow.
        var yaw = MathF.CopySign(coil.Bend, coil.Sway);
        var steer = MathF.Cos(_phase) * yaw;
        var neck = coil.Form == CoilForm.Haspid;
        return joint switch
        {
            CreatureJoint.Body => new(Yaw: -.39f * steer),
            CreatureJoint.Tail => new(Yaw: yaw * (.83f * _follow + .28f * _wave)),
            CreatureJoint.Train => new(Yaw: yaw * (.93f * _tip - .37f * _follow)),
            CreatureJoint.Spine => new(-.92f * Sway, .61f * steer, -.093f * _drive + .041f * _follow),
            CreatureJoint.Neck => new(1.43f * Sway, -.41f * steer, .094f * _wave),
            CreatureJoint.Skull => new(-.4f * Sway, (neck ? .27f : -.21f) * steer,
                .068f * _drive - .041f * _follow - (neck ? .082f * _wave : 0)),
            CreatureJoint.Bow => new(.75f * Sway, -.21f * steer, .044f * _drive),
            CreatureJoint.UpperArm => new(-.075f * side, -.12f * side * _follow,
                -.15f * _drive + .21f * side * (offset > 0 ? _wave : _follow)),
            CreatureJoint.Elbow => new(Pitch: .13f * _drive + .084f * side * _tip),
            CreatureJoint.Sword => new(Pitch: .082f * side * _follow),
            CreatureJoint.Plume or CreatureJoint.Pennon =>
                new(.08f * MathF.Sin(_phase - offset * 2), -.12f * _tip, .082f * _follow),
            _ => default,
        };
    }
}
