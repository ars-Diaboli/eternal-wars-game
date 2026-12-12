using EternalWars.Core.Domain.Battles;
using static System.FormattableString;

namespace EternalWars.Core.Domain.Towns;

/// <summary>A town's fortifications in words, for the fort's window (ADR-099, ADR-106): what a siege builds at a fort level, from the siege's own numbers.</summary>
public static class FortDefences
{
    /// <summary>
    /// The fortifications at <paramref name="fortLevel"/> (none below the Fort): the walls and the gate; the keep and the moat (Citadel); the towers
    /// (Castle); and what the keep's and the towers' shots deal with the town's buildings as they are now (<see cref="SiegeRules.ShotDamage"/>).
    /// </summary>
    public static IReadOnlyList<string> Lines(Town town, int fortLevel)
    {
        ArgumentNullException.ThrowIfNull(town);
        if (fortLevel <= 0)
        {
            return [];
        }

        var lines = new List<string>
        {
            Invariant($"Four wall sections of {SiegeRules.WallHealth(fortLevel)} hit points each, and a gate of {SiegeRules.GateHealth(fortLevel)}"),
        };
        if (fortLevel >= 2)
        {
            lines.Add(Invariant($"The keep ({SiegeRules.TowerHealth} hit points) shoots every round, and a moat stops and hurts the attackers"));
        }

        if (fortLevel >= 3)
        {
            lines.Add("Two towers shoot as well");
        }

        var buildings = SiegeRules.Buildings(town);
        var perShot = Invariant($"{SiegeRules.TowerBaseDamage} + {SiegeRules.TowerDamagePerBuilding} per building");
        if (fortLevel >= 2)
        {
            lines.Add(Invariant($"The keep's shot deals {SiegeRules.KeepShotFactor} × ({perShot}): {SiegeRules.ShotDamage(SiegeStructureKind.Keep, buildings)} now"));
        }

        if (fortLevel >= 3)
        {
            lines.Add(Invariant($"A tower's shot deals {perShot}: {SiegeRules.ShotDamage(SiegeStructureKind.Tower, buildings)} now"));
        }

        return lines;
    }
}
