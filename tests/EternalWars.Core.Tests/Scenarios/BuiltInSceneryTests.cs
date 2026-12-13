using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;

namespace EternalWars.Core.Tests.Scenarios;

/// <summary>
/// The scenery of the built-in maps (ADR-554): woods, stones and remains made for the ground they stand on, that close no way the map had:
/// every entrance the heroes reach without the scenery they still reach with it, and the validator finds nothing new.
/// </summary>
public class BuiltInSceneryTests
{
    public static TheoryData<string> Maps => ["Ember March", "Two Towns", "Frostfang Pass", "Four Banners"];

    private static GameState Create(string name) => name switch
    {
        "Ember March" => EmberMarchScenario.Create(),
        "Two Towns" => TownsScenario.Create(),
        "Frostfang Pass" => FrostfangPassScenario.Create(),
        _ => FourBannersScenario.Create(),
    };

    [Theory]
    [MemberData(nameof(Maps))]
    public void TheScenery_StandsOnItsOwnGround_AndClosesNoWay(string name)
    {
        var state = Create(name);
        var scenery = state.Objects.OfType<Scenery>().ToList();

        Assert.True(scenery.Count >= 9, $"{name}: {scenery.Count} pieces");
        Assert.All(scenery, s => Assert.All(s.OccupiedCells(), c => Assert.Contains(state.Map.GetTerrain(c.Position), s.Definition.Terrains)));
        Assert.DoesNotContain(MapValidator.Validate(state), i => i.Severity != IssueSeverity.Warning);

        var others = state.Objects.Where(o => o is not Scenery).ToList();
        Assert.Equal(Reached(state, others), Reached(state, state.Objects));
    }

    /// <summary>The entrances the heroes reach on foot, given the objects that block (each entrance a place to stop, not to walk through).</summary>
    private static HashSet<MapPosition> Reached(GameState state, IReadOnlyCollection<MapObject> objects)
    {
        var blocked = objects.SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToHashSet();
        var entrances = objects.SelectMany(o => o.OccupiedCells().Where(c => c.Cell == FootprintCell.Visit)).Select(c => c.Position).ToHashSet();
        var seen = new HashSet<MapPosition>();
        var open = new Queue<MapPosition>(state.Heroes.Select(h => h.Position));
        var reached = new HashSet<MapPosition>();
        while (open.TryDequeue(out var tile))
        {
            if (!seen.Add(tile))
            {
                continue;
            }

            foreach (var next in Neighbours(tile).Where(state.Map.Contains))
            {
                if (entrances.Contains(next))
                {
                    reached.Add(next);
                }
                else if (!blocked.Contains(next) && TerrainCatalog.Default.IsPassable(state.Map.GetTerrain(next)))
                {
                    open.Enqueue(next);
                }
            }
        }

        return reached;
    }

    private static IEnumerable<MapPosition> Neighbours(MapPosition tile)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                if (dx != 0 || dy != 0)
                {
                    yield return tile.Offset(dx, dy);
                }
            }
        }
    }
}
