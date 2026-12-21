using EternalWars.Core.Domain.Battles;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Offsets in world units above the straight path between two combat sockets (ADR-739).</summary>
public static class BattleMotion
{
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
