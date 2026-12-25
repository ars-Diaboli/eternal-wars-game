using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Localisation;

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
            Texts.Line("town.fort.walls", ("wall", SiegeRules.WallHealth(fortLevel)), ("gate", SiegeRules.GateHealth(fortLevel))),
        };
        if (fortLevel >= 2)
        {
            lines.Add(Texts.Line("town.fort.keep", ("health", SiegeRules.TowerHealth)));
        }

        if (fortLevel >= 3)
        {
            lines.Add(Texts.Line("town.fort.towers"));
        }

        var buildings = SiegeRules.Buildings(town);
        var perShot = Texts.Line("town.fort.per-shot", ("base", SiegeRules.TowerBaseDamage), ("each", SiegeRules.TowerDamagePerBuilding));
        if (fortLevel >= 2)
        {
            lines.Add(Texts.Line("town.fort.keep-shot", ("factor", SiegeRules.KeepShotFactor), ("shot", perShot),
                ("damage", SiegeRules.ShotDamage(SiegeStructureKind.Keep, buildings))));
        }

        if (fortLevel >= 3)
        {
            lines.Add(Texts.Line("town.fort.tower-shot", ("shot", perShot), ("damage", SiegeRules.ShotDamage(SiegeStructureKind.Tower, buildings))));
        }

        return lines;
    }
}
