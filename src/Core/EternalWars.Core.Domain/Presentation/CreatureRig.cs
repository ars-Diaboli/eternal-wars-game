namespace EternalWars.Core.Domain.Presentation;

/// <summary>Only silhouettes with authored geometry opt out of the painted battle guard (ADR-749).</summary>
public enum CreatureRig
{
    None, Dragon, Steed, Hydra, Griffin, Firebird, Raptor, Pegasus,
    Swordsman, Pikeman, Hammer, Construct, Fiend, Bow, Crossbow,
}

public enum CreatureJoint
{
    Body, Tail, Thigh, Shin, Shoulder, Wrist, Neck, Skull, Jaw, Rider, Arm, Lance, Rein,
    Wing, Forewing, Fan, Primary, Talon, Toe, Train, HindLeg,
    UpperArm, Elbow, Sword, Shield, Pike, Fist, Cleaver, Bow, DrawArm, Nock, Stock,
}

/// <summary>Angles in local radians. A positive pitch lifts the +X muzzle. The two sides share a rest pose.</summary>
public readonly record struct JointAngles(float Roll = 0, float Yaw = 0, float Pitch = 0);

public readonly record struct CreaturePose(float Turn = 0, float Stride = 0, float Beat = 0,
    float Strike = 0, float Fall = 0, float Flinch = 0, float Glide = 0, float Draw = 0, float Pull = 0)
{
    public static CreatureRig RigFor(string id) => id switch
    {
        "necropolis.bone-dragon" or "necropolis.ghost-dragon" or "dragon-utopia.green-dragon"
            or "dragon-utopia.red-dragon" or "dragon-utopia.azure-dragon" or "dragon-utopia.gold-dragon"
            or "dragon-utopia.black-dragon" => CreatureRig.Dragon,
        "haven.lancer" or "haven.champion" or "necropolis.dark-knight" or "necropolis.death-knight" => CreatureRig.Steed,
        "swamp-bestiary.hydra" or "swamp-bestiary.chaos-hydra" => CreatureRig.Hydra,
        "haven.griffin" or "haven.royal-griffin" => CreatureRig.Griffin,
        "sylvan.fire-bird" or "sylvan.phoenix" => CreatureRig.Firebird,
        "stronghold.roc" or "stronghold.thunderbird" => CreatureRig.Raptor,
        "sylvan.pegasus" or "sylvan.silver-pegasus" => CreatureRig.Pegasus,
        "haven.footman" or "haven.crusader" => CreatureRig.Swordsman,
        "haven.pikeman" or "haven.guardian" => CreatureRig.Pikeman,
        "haven.zealot" or "haven.inquisitor" => CreatureRig.Hammer,
        "academy.iron-golem" or "academy.animated-armor" or "neutral.golden-golem" => CreatureRig.Construct,
        "inferno.pit-fiend" or "inferno.pit-lord" => CreatureRig.Fiend,
        "haven.archer" or "sylvan.hunter" or "sylvan.arcane-archer" => CreatureRig.Bow,
        "haven.marksman" => CreatureRig.Crossbow,
        _ => CreatureRig.None,
    };

    // The string snaps forward before the bow arm lowers. Both return to bind pose at the end.
    public static CreaturePose Shot(float aim, bool releasing) =>
        new(Draw: aim, Pull: releasing ? Math.Max(0, 4 * aim - 3) : aim);

    public static bool Feathered(CreatureRig rig) =>
        rig is CreatureRig.Griffin or CreatureRig.Firebird or CreatureRig.Raptor or CreatureRig.Pegasus;

    // Keep the large wing stroke legible even on a long move lasting just 0.6 seconds.
    public static float Wingbeat(float progress, float seconds)
    {
        if (progress is <= 0 or >= 1) return 0;
        var cycles = seconds > 0.42f ? 2 : 1;
        return MathF.Sin(MathF.Tau * cycles * progress);
    }

    // Signed side for wings, diagonal gait for hooves, fan position for the Hydra's heads.
    public JointAngles Rotation(CreatureJoint joint, float side)
    {
        var draw = Math.Max(0, -Strike);
        var drive = Math.Max(0, Strike);
        var step = Stride * side;
        var recoil = Flinch + Fall;
        var sweep = Math.Max(0, -Beat);
        return joint switch
        {
            CreatureJoint.Body => new(Yaw: Turn * 0.39f, Pitch: 0.08f * (draw - drive) + 0.12f * Flinch),
            CreatureJoint.Tail => new(Yaw: -Turn - 0.32f * Stride, Pitch: 0.2f * (drive - Beat)),
            CreatureJoint.Thigh => new(Pitch: 0.58f * step + 0.22f * side * (draw + Fall)),
            CreatureJoint.Shin => new(Pitch: -0.75f * Math.Max(0, step) + 0.51f * Fall),
            CreatureJoint.Shoulder => new(-side * (Beat * 0.59f + draw * 0.14f - Fall * 0.54f), side * 0.27f * drive),
            CreatureJoint.Wrist => new(side * (0.50f * Beat + 0.72f * Fall), -side * (draw * 0.24f + Flinch * 0.38f)),
            // Fold on the upstroke. Open the elbow on the power stroke and trail the tips.
            CreatureJoint.Wing => new(side * (-0.32f * Beat + 0.44f * sweep + 0.31f * Glide + 0.76f * Fall),
                side * (0.40f * drive - 0.23f * draw), 0.32f * Flinch),
            CreatureJoint.Forewing => new(side * (0.30f * Glide + 0.18f * sweep),
                side * (0.29f * Beat - 0.34f * Glide), 0.31f * draw - 0.25f * drive + 0.79f * Fall),
            CreatureJoint.Fan => new(side * (0.34f * Beat + 0.45f * Fall), -side * 0.23f * Turn,
                0.43f * Beat + 0.47f * Flinch + 0.54f * Fall),
            // Here side runs from the inner to the outer group on either hand.
            CreatureJoint.Primary => new(Pitch: side * (0.17f * Beat - 0.09f * Glide + 0.31f * Fall)),
            CreatureJoint.Talon => new(Pitch: 1.03f * drive - 0.40f * draw - 0.77f * Glide + 0.42f * recoil),
            CreatureJoint.Toe => new(Pitch: -0.43f * drive + 0.63f * Glide - 0.49f * Fall),
            CreatureJoint.HindLeg => new(Pitch: -0.72f * Glide - 0.30f * drive + 0.42f * Fall),
            CreatureJoint.Train => new(Yaw: -Turn + side * (0.36f * draw + 0.24f * Glide),
                Pitch: 0.27f * Beat - 0.38f * Glide + 0.38f * drive),
            CreatureJoint.Neck => Neck(side),
            CreatureJoint.Skull => new(Yaw: -0.14f * Turn, Pitch: 0.28f * drive - 0.22f * draw - 0.25f * recoil),
            CreatureJoint.Jaw => new(Pitch: -0.52f * draw - 0.27f * Flinch + 0.10f * drive),
            CreatureJoint.Rein => new(Pitch: 0.12f * Stride + 0.18f * draw - 0.24f * drive + 0.23f * Flinch),
            CreatureJoint.Rider => new(Yaw: 0.38f * Turn, Pitch: 0.18f * draw - 0.38f * drive + 0.08f * Stride + 0.52f * recoil),
            CreatureJoint.Arm => new(Pitch: -0.64f * draw + 0.58f * drive - 0.06f * Stride),
            CreatureJoint.Lance => new(Pitch: draw * 0.71f - drive * 0.98f - 0.11f * Stride - Fall),
            // The elbow lifts the hand on the backswing. Counter-rotate the wrist at contact.
            CreatureJoint.UpperArm => new(Pitch: -0.36f * step - 0.53f * draw + 1.08f * drive - 0.38f * recoil),
            CreatureJoint.Elbow => new(Pitch: 1.55f * draw - 0.68f * drive + 0.27f * Flinch),
            CreatureJoint.Sword => new(Pitch: 0.62f * draw - 1.09f * drive - 0.82f * Fall),
            CreatureJoint.Cleaver => new(Pitch: 1.80f * draw + 0.41f * drive + 0.85f * Draw - Fall),
            CreatureJoint.Shield => new(Pitch: -0.29f * step + 0.45f * draw - 0.26f * drive + 0.68f * Flinch - Fall),
            CreatureJoint.Fist => new(Pitch: -0.34f * step - 0.72f * draw + 1.40f * drive - 0.53f * recoil),
            CreatureJoint.Pike => new(Pitch: 0.18f * draw - 1.29f * drive + 0.11f * Stride + 0.27f * Flinch - Fall),
            CreatureJoint.Bow => new(Pitch: 0.48f * Draw + 0.23f * drive - 0.31f * draw - 0.18f * Stride - recoil),
            CreatureJoint.DrawArm => new(Pitch: -1.02f * Pull - 0.35f * draw + 0.86f * drive + 0.25f * Stride),
            CreatureJoint.Stock => new(Pitch: 0.32f * Draw + 0.16f * drive - 0.38f * draw - 0.11f * Stride - recoil),
            _ => default,
        };
    }

    private JointAngles Neck(float fan)
    {
        // Outer heads wait, then converge. The middle head leads the snap.
        var drive = Math.Max(0, Strike);
        var bite = drive * (1 - 0.64f * Math.Abs(fan) * (1 - drive));
        var draw = Math.Max(0, -Strike);
        return new JointAngles(-fan * (draw * 0.22f - bite * 0.16f), fan * 0.33f * bite - 0.20f * Turn,
            0.35f * draw - (0.57f - 0.14f * Math.Abs(fan)) * bite + 0.30f * Flinch - 0.43f * Fall);
    }
}
