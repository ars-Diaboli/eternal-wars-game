using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Every shipped creature has a skin. Additional content can still use a painted guard.</summary>
public enum CreatureRig
{
    None, Dragon, Steed, Hydra, Griffin, Firebird, Raptor, Pegasus,
    Swordsman, Pikeman, Hammer, Construct, Fiend, Bow, Crossbow,
    Wolf, WolfMount, Hound, Manticore, Courser, Gorgon, Mammoth,
    Cleric, Greatsword, Celestial, Articulated,
}

public enum CreatureJoint
{
    Body, Tail, Thigh, Shin, Shoulder, Wrist, Neck, Skull, Jaw, Rider, Arm, Lance, Rein,
    Wing, Forewing, Fan, Primary, Talon, Toe, Train, HindLeg,
    UpperArm, Elbow, Sword, Shield, Pike, Fist, Cleaver, Bow, DrawArm, Nock, Stock,
    Foreleg, Haunch, Hock, Bite, Ram, Tusk, Trunk, TrunkTip, Sting, Barb,
    Spine, Mantle, Plume, Prayer, Relic, Censer, Greatsword, Polearm, HaloWing, Pennon, Hoof, Joust, Couch,
    Support, Forearm, Grip, Unfurl, Cast, Throw, Gaze, Pulse,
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
            or "dragon-utopia.black-dragon" or "neutral.lich-dragon" or "dragon-utopia.faerie-dragon" => CreatureRig.Dragon,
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
        "haven.monk" or "haven.priest" => CreatureRig.Cleric,
        "haven.paladin" or "haven.sacred-warrior" => CreatureRig.Greatsword,
        "haven.radiant-spirit" or "haven.seraph" => CreatureRig.Celestial,
        "neutral.wolf" or "neutral.dire-wolf" => CreatureRig.Wolf,
        "stronghold.wolf-rider" or "stronghold.wolf-raider" => CreatureRig.WolfMount,
        "inferno.hell-hound" or "inferno.cerberus" => CreatureRig.Hound,
        "dungeon.manticore" or "dungeon.scorpicore" => CreatureRig.Manticore,
        "sylvan.moon-doe" or "sylvan.unicorn" or "inferno.hell-charger" or "inferno.nightmare" => CreatureRig.Courser,
        "swamp-bestiary.gorgon" or "swamp-bestiary.mighty-gorgon" => CreatureRig.Gorgon,
        "neutral.mammoth" => CreatureRig.Mammoth,
        _ when CreatureCatalog.Default.Contains(new(id)) => CreatureRig.Articulated,
        _ => CreatureRig.None,
    };

    // The string snaps forward before the bow arm lowers. Both return to bind pose at the end.
    public static CreaturePose Shot(float aim, bool releasing) =>
        new(Draw: aim, Pull: releasing ? Math.Max(0, 4 * aim - 3) : aim);

    public static bool Feathered(CreatureRig rig) =>
        rig is CreatureRig.Griffin or CreatureRig.Firebird or CreatureRig.Raptor or CreatureRig.Pegasus
            or CreatureRig.Celestial;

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
            CreatureJoint.Spine => new(Yaw: -0.10f * Stride + 0.14f * Turn,
                Pitch: 0.07f * draw - 0.12f * drive - 0.08f * Glide - 0.38f * Fall),
            CreatureJoint.Mantle => new(Yaw: -0.25f * Stride, Pitch: -0.20f * Math.Abs(Stride) - 0.28f * Glide
                + 0.12f * Beat - 0.19f * drive + 0.24f * recoil),
            CreatureJoint.Plume => new(Yaw: -0.32f * Turn, Pitch: 0.14f * Stride + 0.19f * drive - 0.26f * recoil),
            // The cleric opens the casting hand and raises the staff without tipping the censer.
            CreatureJoint.Prayer => new(Pitch: 0.42f * Draw - 0.25f * draw + 0.42f * drive - 0.52f * recoil),
            CreatureJoint.Cast => new(Pitch: 0.50f * Draw + 0.48f * drive - 0.34f * draw - 0.52f * recoil),
            CreatureJoint.Throw => new(Pitch: 1.35f * Draw + 0.90f * drive - 0.47f * draw - 0.42f * recoil),
            CreatureJoint.Gaze => new(Yaw: -0.22f * Turn, Pitch: 0.22f * Draw - 0.37f * drive + 0.24f * draw - 0.46f * Fall),
            CreatureJoint.Pulse => new(side * (0.38f * Draw + 0.29f * Beat - 0.42f * Fall),
                side * (0.36f * drive - 0.34f * draw), 0.17f * Draw + 0.11f * Stride - 0.38f * recoil),
            CreatureJoint.Relic => new(Pitch: 0.13f * Draw + 0.34f * draw - 0.65f * drive + 0.08f * Stride - Fall),
            CreatureJoint.Censer => new(Pitch: -0.42f * Draw + 0.16f * Stride - 0.26f * drive + 0.19f * draw),
            // Both grips travel on the same haft. The elbows follow the rear and leading hands.
            CreatureJoint.Greatsword => new(Pitch: 0.39f * draw - 1.13f * drive - 0.10f * Stride - 0.83f * recoil),
            CreatureJoint.Polearm => new(Pitch: 0.60f * draw - 0.95f * drive - 0.09f * Stride - 0.78f * recoil),
            CreatureJoint.HaloWing => new(side * (-0.48f * Beat + 0.27f * Glide + 0.73f * Fall),
                side * (0.25f * drive - 0.18f * draw), 0.15f * recoil),
            CreatureJoint.Unfurl => new(Yaw: side * (0.93f * Glide + 0.24f * drive)),
            CreatureJoint.Pennon => new(Yaw: -0.18f * Stride, Pitch: -0.19f * Stride - 0.15f * drive),
            CreatureJoint.Hoof => new(Pitch: -0.64f * Math.Max(0, step) + 0.42f * Fall),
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
            // The Lancer brings an upright lance down to the height the Champion already carries it at.
            CreatureJoint.Joust => new(Pitch: 0.46f * draw - 1.65f * drive - 0.11f * Stride - Fall),
            CreatureJoint.Couch => new(Pitch: 0.64f * draw + 0.08f * drive - 0.07f * Stride - Fall),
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
            // Opposite diagonals carry the weight. Reach with both paws when striking from flight.
            CreatureJoint.Foreleg => new(Pitch: 0.63f * step + 0.24f * draw + 0.73f * drive - 0.62f * Glide + 0.49f * Fall),
            CreatureJoint.Haunch => new(Pitch: -0.56f * step - 0.38f * drive - 0.81f * Glide + 0.34f * Fall),
            CreatureJoint.Hock => new(Pitch: -0.70f * Math.Max(0, step) - 0.51f * draw + 0.28f * Glide + 0.37f * Fall),
            CreatureJoint.Bite => new(Yaw: side * (0.32f * drive - 0.28f * draw) - 0.20f * Turn,
                Pitch: 0.48f * draw - (0.43f - 0.17f * Math.Abs(side)) * drive + 0.12f * Stride - 0.35f * recoil),
            CreatureJoint.Ram => new(Pitch: 0.21f * draw - 0.72f * drive + 0.10f * Stride - 0.38f * recoil),
            CreatureJoint.Tusk => new(Pitch: -0.26f * draw + 0.34f * drive + 0.06f * Stride - 0.23f * recoil),
            CreatureJoint.Trunk => new(Yaw: 0.24f * Stride, Pitch: -0.36f * draw + 0.94f * drive + 0.31f * recoil),
            CreatureJoint.TrunkTip => new(Pitch: -0.28f * Stride + 0.51f * draw + 0.62f * drive - 0.57f * Fall),
            CreatureJoint.Sting => new(Yaw: 0.26f * Turn, Pitch: 0.25f * draw - 0.98f * drive + 0.22f * Glide + 0.47f * Fall),
            // Uncurl the tip as the tail falls so the point clears the lion's own shoulder.
            CreatureJoint.Barb => new(Pitch: 0.45f * draw + 1.39f * drive + 0.19f * Beat - 0.37f * Flinch),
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
