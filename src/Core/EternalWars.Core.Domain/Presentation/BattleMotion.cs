using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Battle poses, close ranks and flight paths (ADR-739).</summary>
public static class BattleMotion
{
    /// <summary>Fit close ranks once from their opening formation. Movement, losses and control spells
    /// must not change the body scale, including when rebuilding a battle from a save.</summary>
    public static bool CloseRanks(BattleState battle, BattleSide owner)
    {
        ArgumentNullException.ThrowIfNull(battle);
        var stacks = owner == BattleSide.Attacker ? battle.PendingStacks.Attackers : battle.PendingStacks.Defenders;
        var lastColumn = -1;
        var bottom = 0;
        foreach (var (stack, position) in BattleSetup.FormationPositions(stacks, battle.Participant(owner).Formation))
        {
            if (position.X == lastColumn && position.Y - bottom <= 1) return true;
            lastColumn = position.X;
            bottom = position.Y + stack.Creature.Size.Cells();
        }

        return false;
    }

    /// <summary>Cells beside a packed stack that its count would cover in melee.</summary>
    public static CellRect ReadoutStrip(CellRect body, BattleSide facing) =>
        new(facing == BattleSide.Attacker ? body.Right : body.X - 1, body.Y, 1, body.Height);

    // Match the exact endpoints, including for a shot into a tower or a stack in flight.
    public static float Arc(float t) => 4 * t * (1 - t);

    public static float Flight(float distance, float t) =>
        Arc(t) * Math.Clamp(distance * 0.26f, 0.35f, 1.65f);

    public static float ShotRise(WarMachineKind? kind, float distance) => kind switch
    {
        WarMachineKind.Catapult => Math.Min(3.2f, distance * 0.32f),
        WarMachineKind.Ballista or WarMachineKind.Cannon or WarMachineKind.Glaivethrower => distance * 0.025f,
        _ => Math.Min(0.9f, distance * 0.075f),
    };
}
