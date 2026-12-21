namespace EternalWars.Core.Domain.Presentation;

/// <summary>Only silhouettes with authored geometry opt out of the painted battle guard (ADR-749).</summary>
public enum CreatureRig { None, Dragon, Steed, Hydra }

public enum CreatureJoint
{
    Body, Tail, Thigh, Shin, Shoulder, Wrist, Neck, Skull, Jaw, Rider, Arm, Lance, Rein,
}

/// <summary>Angles in local radians. A positive pitch lifts the +X muzzle. The two sides share a rest pose.</summary>
public readonly record struct JointAngles(float Roll = 0, float Yaw = 0, float Pitch = 0);

public readonly record struct CreaturePose(float Turn = 0, float Stride = 0, float Beat = 0,
    float Strike = 0, float Fall = 0, float Flinch = 0)
{
    public static CreatureRig RigFor(string id) => id switch
    {
        "necropolis.bone-dragon" or "necropolis.ghost-dragon" or "dragon-utopia.green-dragon"
            or "dragon-utopia.red-dragon" or "dragon-utopia.azure-dragon" or "dragon-utopia.gold-dragon"
            or "dragon-utopia.black-dragon" => CreatureRig.Dragon,
        "haven.lancer" or "haven.champion" or "necropolis.dark-knight" or "necropolis.death-knight" => CreatureRig.Steed,
        "swamp-bestiary.hydra" or "swamp-bestiary.chaos-hydra" => CreatureRig.Hydra,
        _ => CreatureRig.None,
    };

    // Signed side for wings, diagonal gait for hooves, fan position for the Hydra's heads.
    public JointAngles Rotation(CreatureJoint joint, float side)
    {
        var draw = Math.Max(0, -Strike);
        var drive = Math.Max(0, Strike);
        var step = Stride * side;
        var recoil = Flinch + Fall;
        return joint switch
        {
            CreatureJoint.Body => new(Yaw: Turn * 0.39f, Pitch: 0.08f * (draw - drive) + 0.12f * Flinch),
            CreatureJoint.Tail => new(Yaw: -Turn - 0.32f * Stride, Pitch: 0.2f * (drive - Beat)),
            CreatureJoint.Thigh => new(Pitch: 0.58f * step + 0.22f * side * (draw + Fall)),
            CreatureJoint.Shin => new(Pitch: -0.75f * Math.Max(0, step) + 0.51f * Fall),
            CreatureJoint.Shoulder => new(-side * (Beat * 0.59f + draw * 0.14f - Fall * 0.54f), side * 0.27f * drive),
            CreatureJoint.Wrist => new(side * (0.50f * Beat + 0.72f * Fall), -side * (draw * 0.24f + Flinch * 0.38f)),
            CreatureJoint.Neck => Neck(side),
            CreatureJoint.Skull => new(Yaw: -0.14f * Turn, Pitch: 0.28f * drive - 0.22f * draw - 0.25f * recoil),
            CreatureJoint.Jaw => new(Pitch: -0.52f * draw - 0.27f * Flinch + 0.10f * drive),
            CreatureJoint.Rein => new(Pitch: 0.12f * Stride + 0.18f * draw - 0.24f * drive + 0.23f * Flinch),
            CreatureJoint.Rider => new(Yaw: 0.38f * Turn, Pitch: 0.18f * draw - 0.38f * drive + 0.08f * Stride + 0.52f * recoil),
            CreatureJoint.Arm => new(Pitch: -0.64f * draw + 0.58f * drive - 0.06f * Stride),
            CreatureJoint.Lance => new(Pitch: draw * 0.71f - drive * 0.98f - 0.11f * Stride - Fall),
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
