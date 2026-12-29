namespace EternalWars.Core.Domain.Presentation;

internal readonly partial struct TravelPose
{
    private JointAngles Flight(WingProfile wing, CreatureJoint joint, float side, float offset)
    {
        var form = wing.Form;
        var trail = MathF.Sin(_phase - 1.65f);
        if (joint is CreatureJoint.Wing or CreatureJoint.HaloWing or CreatureJoint.Shoulder or CreatureJoint.Unfurl or
            CreatureJoint.Wrist or CreatureJoint.Forewing or CreatureJoint.Fan or CreatureJoint.Primary)
            return Wing(form, joint, side, offset, trail);
        if (joint is CreatureJoint.Body or CreatureJoint.Spine or CreatureJoint.Neck or CreatureJoint.Bite or
            CreatureJoint.Skull or CreatureJoint.Rein or CreatureJoint.Jaw or CreatureJoint.Rider or CreatureJoint.Joust)
            return HeadAndTorso(form, joint, side, trail);
        var tuck = wing.Tuck * (_drive + .12f * _brake);
        var dragon = form is WingForm.Dragon or WingForm.FaerieDragon;
        if (joint is CreatureJoint.Tail or CreatureJoint.Train or CreatureJoint.Sting or CreatureJoint.Barb
            or CreatureJoint.Plume or CreatureJoint.Mantle)
            return Trail(joint, side, dragon, tuck, trail);
        return Limbs(form, joint, side, offset, tuck, dragon);
    }

    private JointAngles Wing(WingForm form, CreatureJoint joint, float side, float offset, float trail)
    {
        switch (joint)
        {
            case CreatureJoint.Wing:
            case CreatureJoint.HaloWing:
            case CreatureJoint.Shoulder:
                // The wyvern bears weight on the wrist at rest. Lift that
                // link and spread its membrane independently at the wrist.
                var open = form switch
                {
                    WingForm.Wyvern => -.36f,
                    WingForm.Gargoyle or WingForm.Manticore => .68f,
                    WingForm.Angel or WingForm.Pegasus or WingForm.Imp or WingForm.Familiar or WingForm.Devil => .52f,
                    WingForm.Dragon => .39f,
                    WingForm.Firebird => .02f - .16f * _brake,
                    WingForm.Roc => .08f,
                    _ => .21f,
                };
                var stroke = form == WingForm.Insect ? -_stroke * MathF.Cos(_phase + .63f * offset) : _wave;
                var sweep = form switch
                {
                    WingForm.Roc or WingForm.Firebird or WingForm.Pegasus => .49f,
                    WingForm.Insect or WingForm.FaerieDragon => .27f * MathF.Sin(_phase + .63f * offset),
                    WingForm.Wyvern => -.28f,
                    _ => .18f,
                };
                return new(side * (open + stroke - .13f * _brake) - .32f * _bank,
                    side * (sweep - .17f * _fold + .12f * _brake), -.10f * _follow);
            case CreatureJoint.Unfurl:
                return new(Yaw: side * (.98f - .23f * _fold + .09f * _brake));
            case CreatureJoint.Wrist:
            case CreatureJoint.Forewing:
                if (form == WingForm.Wyvern)
                    return new(side * (.94f + .19f * _follow), side * .17f * _fold);
                // Faerie dragons have overlapping upper and lower membranes.
                if (form == WingForm.FaerieDragon)
                    return new(side * (.31f * _follow - .15f * offset), side * .19f * offset, .16f * offset * _tip);
                return new(side * (.39f * _follow + .10f * _fold), side * (.19f - .43f * _fold),
                    .19f * (_tip - _wave));
            case CreatureJoint.Fan:
                return new(.32f * side * _tip, side * (.13f * _brake - .18f * _fold), -.21f * _follow);
            case CreatureJoint.Primary:
                // Here side names the feather within a fan.
                return new(Pitch: side * (.14f + .11f * _brake - .13f * _fold) - .093f * trail);
            default:
                return default;
        }
    }

    private JointAngles HeadAndTorso(WingForm form, CreatureJoint joint, float side, float trail)
    {
        var dragon = form is WingForm.Dragon or WingForm.FaerieDragon;
        var lean = form switch
        {
            WingForm.Angel => .097f,
            WingForm.Gargoyle or WingForm.Imp or WingForm.Harpy => .35f,
            WingForm.Pixie or WingForm.Familiar or WingForm.Devil or WingForm.Insect => .24f,
            _ => 0,
        };
        switch (joint)
        {
            case CreatureJoint.Body:
                return new(_bank, -.32f * _bank, (dragon ? .52f : 1) * _pitch - .45f * lean * _drive);
            case CreatureJoint.Spine:
                return new(-.31f * _bank, .23f * _bank, -.55f * lean * _drive + .045f * _follow);
            case CreatureJoint.Neck:
            case CreatureJoint.Bite:
                // The two heads of a lich dragon look to opposite sides.
                return new(-.48f * _bank, .12f * side + .06f * trail,
                    _head * (-.55f * _pitch + .065f * _follow + .063f * side * trail - (dragon ? .17f : .07f) * _drive));
            case CreatureJoint.Skull:
            case CreatureJoint.Rein:
                return new(-.43f * _bank, -.045f * trail, .76f * lean * _drive - .50f * _pitch
                    + (dragon ? .14f : .036f) * _drive - .042f * _tip);
            case CreatureJoint.Jaw:
                return new(Pitch: -.085f * Math.Max(0, _follow) - .059f * _brake);
            case CreatureJoint.Rider:
                return new(-.68f * _bank, .23f * _bank, -.19f * _drive - .71f * _pitch + .052f * _tip);
            case CreatureJoint.Joust:
                return new(Pitch: .16f * _drive + .041f * trail);
            default:
                return default;
        }
    }

    private JointAngles Trail(CreatureJoint joint, float side, bool dragon, float tuck, float trail)
    {
        switch (joint)
        {
            case CreatureJoint.Tail:
                if (dragon) return new(Yaw: -.91f * _bank + .18f * trail,
                    Pitch: -.69f * _pitch - .13f + .11f * _tip);
                return new(Yaw: -.91f * _bank + .18f * trail,
                    Pitch: .17f * _tip - .11f * _drive - .09f * _brake);
            case CreatureJoint.Train:
                // Dragon tails curl back towards +X. The tip must counter
                // the base as it lifts, unlike a rearward feather train.
                if (dragon) return new(Yaw: .19f * MathF.Sin(_phase - 2.26f) - .46f * _bank,
                    Pitch: .11f + .064f * trail - .08f * _tip);
                return new(.095f * side * trail, .16f * MathF.Sin(_phase - 2.26f) - .46f * _bank,
                    .16f * trail + .06f * side * _follow - _pitch - .15f);
            case CreatureJoint.Sting:
                return new(Yaw: .24f * trail, Pitch: -.33f * _drive + .12f * _follow);
            case CreatureJoint.Barb:
                return new(Pitch: .31f * tuck + .18f * trail);
            case CreatureJoint.Plume:
            case CreatureJoint.Mantle:
                return new(.09f * trail, -.15f * _bank, (joint == CreatureJoint.Mantle ? -.24f : .14f) * _drive + .12f * _tip);
            default:
                return default;
        }
    }

    private JointAngles Limbs(WingForm form, CreatureJoint joint, float side, float offset, float tuck, bool dragon)
    {
        var reach = _brake - .37f * tuck;
        switch (joint)
        {
            case CreatureJoint.Haunch:
                return new(.065f * side, Pitch: -tuck + .11f * _follow + .17f * _brake);
            case CreatureJoint.Hock:
                if (offset > 0) return new(Pitch: -.72f * tuck + .18f * reach);
                return new(Pitch: (dragon ? -.28f : .29f) * tuck + .14f * _tip);
            case CreatureJoint.Foreleg:
                if (dragon) return new(Pitch: .18f * tuck + .39f * _brake + .12f * _drive);
                return new(Pitch: (form == WingForm.Pegasus ? .67f : -.39f) * tuck
                    + .45f * _brake + .11f * _lead * side * _drive);
            case CreatureJoint.Hoof:
                if (form == WingForm.Pegasus) return new(Pitch: -1.32f * tuck + .12f * _tip);
                return new(Pitch: -.29f * tuck + .18f * reach);
            case CreatureJoint.Talon:
                return new(.07f * side, Pitch: -.82f * tuck + .57f * _brake + .12f * _tip);
            case CreatureJoint.Toe:
                return new(Pitch: (dragon ? -.60f : .38f) * tuck + .21f * reach);
            case CreatureJoint.Thigh:
                return new(.07f * side, Pitch: tuck * (.23f * side * _lead - .34f) + .21f * _brake);
            case CreatureJoint.Shin:
                return new(Pitch: -.71f * tuck + .10f * _tip);
            case CreatureJoint.UpperArm:
            case CreatureJoint.Fist:
            case CreatureJoint.Prayer:
                // Leave both arms on polearms and the radiant spirit's pike.
                if (form is WingForm.Devil or WingForm.Familiar) return default;
                return new(-.12f * side, .11f * side * _follow, .33f * reach + .14f * side * _lead * _drive);
            case CreatureJoint.Forearm when form == WingForm.Gargoyle:
            case CreatureJoint.Elbow when form is WingForm.Pixie or WingForm.Angel:
                return new(Pitch: .24f * tuck + .09f * _tip);
            default:
                return default;
        }
    }
}
