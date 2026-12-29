namespace EternalWars.Core.Domain.Presentation;

internal readonly partial struct TravelPose
{
    private JointAngles Drift(DriftProfile drift, CreatureJoint joint, float side, float offset)
    {
        var form = drift.Form;
        var trail = drift.Trail;
        var stream = trail * (.79f * _drive + .34f * _brake + .21f * _follow);
        if (form == DriftForm.Weaver && joint is CreatureJoint.Shoulder or CreatureJoint.Wrist or CreatureJoint.Toe)
        {
            // Alternating gait labels on the spider don't identify the physical flank.
            // Draw the feet under the abdomen in sequence, front legs reaching out first.
            var flank = side * (((int)MathF.Round((offset + 1) * 1.5f) & 1) == 0 ? -1 : 1);
            var ripple = MathF.Sin(_phase - 1.34f * offset);
            var gather = stream + .052f * ripple;
            var open = (1 - offset) * .19f * _brake;
            return joint switch
            {
                CreatureJoint.Shoulder => new(-.46f * flank * gather, flank * (open - .48f * gather), .08f * ripple),
                CreatureJoint.Wrist => new(-flank * gather, Pitch: -.18f * gather + open),
                _ => new(.25f * flank * gather, Pitch: -.36f * gather + open),
            };
        }

        if (form == DriftForm.Eye)
        {
            // Continue a travelling wave around each ring. The eye itself
            // counter-rotates independently of the trailing feelers.
            var ring = _phase - MathF.PI * offset;
            if (joint == CreatureJoint.Pulse)
                return new(.19f * MathF.Sin(ring), side * .17f * _follow, stream + .15f * MathF.Cos(ring));
            if (joint == CreatureJoint.Thigh)
                return new(.21f * MathF.Cos(ring), -.09f * side * _tip, -stream + .25f * MathF.Sin(ring));
            if (joint == CreatureJoint.Gaze)
                return new(-.5f * _bank, .12f * _wave, -.73f * _pitch);
        }

        if (form == DriftForm.Orb)
        {
            // The concentric hoops precess on different axes around a still core.
            return joint switch
            {
                CreatureJoint.Body => new(_bank, -.32f * _bank, _pitch),
                CreatureJoint.Mantle => new(.85f * _wave, .57f * _drive, .46f * _follow),
                CreatureJoint.Train => new(-.68f * _follow, -.88f * _wave, -.73f * _drive),
                CreatureJoint.Neck => new(.47f * _tip, .64f * _follow, .52f * _wave),
                CreatureJoint.Skull => new(-_bank, .19f * _wave, -_pitch),
                _ => default,
            };
        }

        // The wide, grounded base of these elementals rolls into the floor
        // if it follows the shoulders. Turn it in yaw and lean from the spine.
        if (form is DriftForm.Earth or DriftForm.Water or DriftForm.Veil)
        {
            if (joint == CreatureJoint.Body) return new(Yaw: -.42f * _bank);
            if (joint == CreatureJoint.Tail) return new(Yaw: trail * _tip);
            if (joint == CreatureJoint.Mantle && form == DriftForm.Earth) return new(Yaw: .11f * _tip);
        }

        return DriftBody(form, joint, side, trail, stream);
    }

    private JointAngles DriftBody(DriftForm form, CreatureJoint joint, float side, float trail, float stream)
    {
        var reach = .26f * _brake - .16f * _drive;
        var twist = form switch
        {
            DriftForm.Wind => .37f * _wave,
            DriftForm.Fire => .22f * _wave + .09f * MathF.Sin(2 * _phase),
            DriftForm.Water => .27f * _follow,
            DriftForm.Veil => .31f * _tip,
            DriftForm.Earth => .055f * _wave,
            DriftForm.Efreet or DriftForm.Djinn => .28f * _lead * _drive + .081f * _wave,
            _ => .12f * _wave,
        };
        switch (joint)
        {
            case CreatureJoint.Body:
                return new(_bank, -.42f * _bank, .59f * _pitch);
            case CreatureJoint.Spine:
                return form is DriftForm.Water or DriftForm.Earth or DriftForm.Veil
                    ? new(.74f * _bank, twist, _pitch) : new(-.31f * _bank, twist, .41f * _pitch);
            case CreatureJoint.Neck:
            case CreatureJoint.Bite:
                return new(-.37f * _bank, -.23f * twist, .24f * _brake - .21f * _pitch);
            case CreatureJoint.Gaze:
            case CreatureJoint.Skull:
                return new(-.48f * _bank, .35f * _bank - .76f * twist, -.76f * _pitch + .043f * _tip * _head);
            case CreatureJoint.Jaw:
                return new(Pitch: -(form == DriftForm.Specter ? .29f : .086f) * Math.Max(0, _wave));
            case CreatureJoint.Mantle:
                return new(-.72f * _bank, trail * _tip, -stream + .12f * _tip);
            case CreatureJoint.Train:
                return new(.28f * _bank, .28f * _follow, -.64f * stream);
            case CreatureJoint.Tail:
                return form == DriftForm.Weaver ? new(Yaw: -.15f * _wave, Pitch: .096f * _tip)
                    : new(.37f * trail * _tip, trail * _follow - twist, -stream + .16f * _tip);
            case CreatureJoint.Thigh:
                return new(.12f * side, Pitch: -.44f * stream + side * _lead * .22f * _drive + reach);
            case CreatureJoint.Shin:
                return new(Pitch: -.85f * stream + .12f * _tip);
            case CreatureJoint.Hoof:
                return new(Pitch: -.24f * stream + .076f * _wave);
            case CreatureJoint.Fist:
                return new(-.14f * side, .14f * _bank, side == 0 ? -.07f * _wave : .38f * _drive + reach);
            case CreatureJoint.Prayer:
            case CreatureJoint.Cast:
                return new(-.26f * side * _drive, side * .14f * _follow, .20f * _drive + side * .19f * _wave);
            case CreatureJoint.UpperArm:
                var swing = form == DriftForm.Earth ? .07f : .27f;
                return new(-side * stream * .58f, side * .17f * _follow, swing * side * _wave + reach);
            case CreatureJoint.Elbow:
                return new(Pitch: .18f * _drive - .14f * side * _follow);
            case CreatureJoint.Censer:
                return new(.14f * _tip, -.24f * _follow, .28f * _tip - .31f * _brake);
            case CreatureJoint.Plume:
                return new(.15f * _bank, .16f * _tip, .16f * _drive + .07f * _wave);
            default:
                return default;
        }
    }
}
