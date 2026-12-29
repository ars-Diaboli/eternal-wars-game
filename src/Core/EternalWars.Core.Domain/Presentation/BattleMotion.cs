using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

public enum RankSpacing { Open, Close, Packed }

/// <summary>Offsets in world units, angles in radians. Drive runs from −1 at wind-up to +1 at
/// contact. Aim holds the target bearing through the swing. The plate stays put.</summary>
public readonly record struct StrikePose(float Reach, float Lift, float Turn, float Stroke, float Drive, float Aim);

/// <summary>Sample the wind-up and drive separately from recovery so contact can coincide with the hit.</summary>
public readonly record struct BattleStrike(float Draw, float Reach, float Lift, float Turn, float Stroke, float Windup)
{
    public StrikePose Approach(float progress)
    {
        var pull = Math.Clamp(progress / Windup, 0, 1);
        var drive = Math.Clamp((progress - Windup) / (1 - Windup), 0, 1);
        var weight = Ease(drive);
        var back = Ease(pull) * (1 - weight);
        return new StrikePose((Reach * weight) - (Draw * back), Lift * BattleMotion.Arc(progress),
            Turn * (weight - (0.65f * back)), Stroke * (back - weight), weight - back,
            Ease(Math.Clamp(progress * 2, 0, 1)));
    }

    public StrikePose Recover(float progress)
    {
        var remaining = (1 - progress) * (1 - progress);
        return new StrikePose(Reach * remaining, 0, Turn * remaining, -Stroke * remaining, remaining, Ease(1 - progress));
    }

    private static float Ease(float t) => t * t * (3 - (2 * t));
}

/// <summary>Battle poses, close ranks and flight paths (ADR-739).</summary>
public static class BattleMotion
{
    /// <summary>Fit close ranks once from their opening formation. Movement, losses and control spells
    /// must not change the body scale, including when rebuilding a battle from a save.</summary>
    public static RankSpacing Spacing(BattleState battle, BattleSide owner)
    {
        ArgumentNullException.ThrowIfNull(battle);
        var stacks = owner == BattleSide.Attacker ? battle.PendingStacks.Attackers : battle.PendingStacks.Defenders;
        var lastColumn = -1;
        var bottom = 0;
        var spacing = RankSpacing.Open;
        foreach (var (stack, position) in BattleSetup.FormationPositions(stacks, battle.Participant(owner).Formation))
        {
            if (position.X == lastColumn)
            {
                if (position.Y == bottom) return RankSpacing.Packed;
                if (position.Y == bottom + 1) spacing = RankSpacing.Close;
            }
            lastColumn = position.X;
            bottom = position.Y + stack.Creature.Size.Cells();
        }

        return spacing;
    }

    /// <summary>Uniform fit. Rows without a gap have less projected height available at the far edge.</summary>
    public static float GuardScale(RankSpacing spacing, bool flying, float extent, float width, float height)
    {
        var span = spacing == RankSpacing.Open ? 1.12f : 0.78f;
        var fit = extent * span / Math.Max(width, height * 0.94f);
        return spacing switch
        {
            RankSpacing.Packed => Math.Min(fit, extent * (flying ? 0.58f : 0.61f) / height),
            RankSpacing.Close when flying => Math.Min(fit, extent * 0.68f / height),
            _ => fit,
        };
    }

    public static BattleStrike Strike(CreatureDefinition creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        // The large winged bodies sweep down. A flying mount also uses this path.
        if (creature.HasTag(CreatureTags.Dragon)) return new(0.14f, 0.53f, 0.18f, 0.34f, 0.68f, 0.42f);
        if (creature.IsFlying) return new(0.08f, 0.40f, 0.24f, 0.29f, 0.88f, 0.28f);
        if (creature.HasTag(CreatureTags.Mounted)) return new(0.10f, 0.49f, 0.07f, 0.18f, 0, 0.23f);
        // Bare fists have a shorter reach than the animated armour's blade.
        if (creature.Id.Value is "academy.iron-golem" or "neutral.golden-golem")
            return new(0.15f, 0.53f, 0.025f, 0.43f, 0, 0.52f);
        if (creature.HasTag(CreatureTags.Giant) || creature.HasTag(CreatureTags.Construct))
            return new(0.15f, 0.30f, 0.025f, 0.43f, 0, 0.52f);
        if (creature.HasTag(CreatureTags.Beast) || creature.HasTag(CreatureTags.Reptile))
            return new(0.10f, 0.40f, 0.13f, 0.24f, 0, 0.33f);
        return new(0.09f, 0.32f, 0.045f, 0.48f, 0, 0.36f);
    }

    /// <summary>Cells beside a packed stack that its count would cover in melee.</summary>
    public static CellRect ReadoutStrip(CellRect body, BattleSide facing) =>
        new(facing == BattleSide.Attacker ? body.Right : body.X - 1, body.Y, 1, body.Height);

    // Match the exact endpoints, including for a shot into a tower or a stack in flight.
    public static float Arc(float t) => 4 * t * (1 - t);

    public static float Flight(float distance, float t)
    {
        // Ease the vertical speed to zero at liftoff and touchdown, keeping the apex.
        var arc = Arc(t);
        return arc * arc * (2 - arc) * Math.Clamp(distance * 0.26f, 0.35f, 1.65f);
    }

    public static float ShotRise(WarMachineKind? kind, float distance) => kind switch
    {
        WarMachineKind.Catapult => Math.Min(3.2f, distance * 0.32f),
        WarMachineKind.Ballista or WarMachineKind.Cannon or WarMachineKind.Glaivethrower => distance * 0.025f,
        _ => Math.Min(0.9f, distance * 0.075f),
    };
}
