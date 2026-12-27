using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Editing.Checks;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The one flood over a map's cells (<see cref="MapFlood"/>) the map checks, connectivity and the terrain fill spread with.</summary>
public class MapFloodTests
{
    [Fact]
    public void ACell_IsReachedOnce_OffTheMapNever_AndEachLevelHasItsOwnCells()
    {
        var flood = new MapFlood(4, 3, 2);

        Assert.True(flood.Add(new MapPosition(1, 0)));
        Assert.False(flood.Add(new MapPosition(1, 0)));
        Assert.True(flood.Add(new MapPosition(0, 1)));
        Assert.True(flood.Add(new MapPosition(1, 0, 1)));
        Assert.False(flood.Add(new MapPosition(4, 0)));
        Assert.False(flood.Add(new MapPosition(-1, 0)));
        Assert.False(flood.Add(new MapPosition(0, 3)));
        Assert.False(flood.Add(new MapPosition(0, 0, 2)));

        Assert.Equal(3, flood.Count);
        Assert.True(flood.Contains(new MapPosition(1, 0, 1)));
        Assert.False(flood.Contains(new MapPosition(0, 0)));
        Assert.False(flood.Contains(new MapPosition(9, 9)));
        Assert.Equal([new MapPosition(1, 0), new MapPosition(0, 1), new MapPosition(1, 0, 1)], flood);
    }

    [Fact]
    public void CellsComeOut_InTheOrderTheyWereAdded_AndAddAgain_QueuesAReachedCellOnceMore()
    {
        var flood = new MapFlood(3, 3, 1);
        flood.Add(new MapPosition(2, 2));
        flood.Add(new MapPosition(0, 0));
        flood.AddAgain(new MapPosition(2, 2));
        flood.AddAgain(new MapPosition(1, 1)); // not reached before: reached now, queued once
        flood.AddAgain(new MapPosition(5, 5)); // off the map: nothing

        var taken = new List<MapPosition>();
        while (flood.TryNext(out var position))
        {
            taken.Add(position);
        }

        Assert.Equal([new MapPosition(2, 2), new MapPosition(0, 0), new MapPosition(2, 2), new MapPosition(1, 1)], taken);
        Assert.Equal([new MapPosition(2, 2), new MapPosition(0, 0), new MapPosition(1, 1)], flood);
    }

    [Fact]
    public void WhereAHeroCanWalk_IsTheSameCellsInTheSameOrder_AsTheFloodOverAHashSetGave()
    {
        var worlds = Worlds().ToList();
        foreach (var state in worlds)
        {
            var start = state.Heroes[0].Position;
            Assert.Equal(HashSetReachable(state, start), MapConnectivity.Reachable(state, start));
        }

        var gated = worlds[2];
        Assert.Contains(new MapPosition(0, 2, 1), MapConnectivity.Reachable(gated, gated.Heroes[0].Position)); // through the gate
    }

    [Fact]
    public void TheArenasDayOneReach_IsTheSameCellsInTheSameOrder_AsTheFloodOverAHashSetGave()
    {
        foreach (var state in Worlds())
        {
            foreach (var player in state.Players)
            {
                Assert.Equal(HashSetDayOneReach(state, player.Id), ArenaCheck.DayOneReach(state, player.Id));
            }
        }
    }

    [Fact]
    public void TheFill_TakesTheJoinedTilesOfTheSameTerrain_AsBefore()
    {
        var editor = TestEditor.World(
            "dd.dd",
            "d..#d",
            "dd.dd",
            "....d");
        var dirt = new[] { (0, 0), (1, 0), (0, 1), (0, 2), (1, 2) }.Select(t => new MapPosition(t.Item1, t.Item2)).ToList();

        Assert.Equal(dirt.Count, editor.Terrain.Fill(new MapPosition(0, 0), TerrainType.Snow));

        Assert.All(dirt, t => Assert.Equal(TerrainType.Snow, editor.Scenario.Map.GetTerrain(t)));
        Assert.Equal(TerrainType.Dirt, editor.Scenario.Map.GetTerrain(new MapPosition(3, 0))); // across the grass: not joined
        Assert.Equal(TerrainType.Dirt, editor.Scenario.Map.GetTerrain(new MapPosition(4, 3)));
        Assert.Equal(0, editor.Terrain.Fill(new MapPosition(0, 0), TerrainType.Snow));
    }

    /// <summary>Maps with rock, a guard, a pickup, a gate pair between the levels and a town: the cases the floods treat apart.</summary>
    private static IEnumerable<GameState> Worlds()
    {
        var plain = Create("A.#..", "..#..", "..#.B");
        yield return plain;

        var guarded = Create("A.#....", ".......", "..#..~B", "##..#~~");
        Add<MonsterGuard>(guarded, BuiltInMapObjects.Monster, 2, 1);
        Add<TreasureChest>(guarded, BuiltInMapObjects.TreasureChest, 4, 0);
        yield return guarded;

        var gated = CreateLevels(
            ["A...#...B", "....#....", "....#...."],
            [".........", "..#####..", "........."]);
        var surface = Add<TwoWayGate>(gated, BuiltInMapObjects.SubterraneanGate, 1, 0);
        var underground = Add<TwoWayGate>(gated, BuiltInMapObjects.SubterraneanGate, 6, 0, 1);
        Link(surface, underground);
        yield return gated;

        var town = Create(
            "A..............",
            "...............",
            "...............",
            "...............",
            "...............",
            "...............",
            "...............",
            "...............",
            "............B..");
        AddTown(town, TownIds.Haven, 5, 0, Red);
        yield return town;
    }

    // The floods as they were written before MapFlood, over a HashSet and a queue: the reference for order and result.

    private static List<MapPosition> HashSetReachable(GameState state, MapPosition start)
    {
        var reached = new HashSet<MapPosition> { start };
        var landed = new HashSet<MapPosition> { start };
        var open = new Queue<MapPosition>([start]);
        while (open.TryDequeue(out var position))
        {
            if (!landed.Contains(position) && state.ObjectCellAt(position) is { Cell: FootprintCell.Visit, Object: var entered })
            {
                if (entered.TeleportTarget is not null && state.TeleportDestination(entered) is { } exit && landed.Add(exit))
                {
                    reached.Add(exit);
                    open.Enqueue(exit);
                    continue;
                }

                if (entered is not (MonsterGuard or ResourcePile or TreasureChest or ArtifactPickup) && entered.EndsRoute)
                {
                    continue;
                }
            }

            foreach (var next in DirectionExtensions.All.Select(position.Step))
            {
                if (state.Map.Contains(next) && state.Terrains.IsPassable(state.Map.GetTerrain(next))
                    && state.ObjectCellAt(next) is not { Cell: FootprintCell.Blocked } && reached.Add(next))
                {
                    open.Enqueue(next);
                }
            }
        }

        return [.. reached];
    }

    private static List<MapPosition> HashSetDayOneReach(GameState scenario, PlayerId player)
    {
        var reached = new HashSet<MapPosition>();
        var open = new Queue<MapPosition>();
        foreach (var start in scenario.HeroesOf(player).Select(h => h.Position)
                     .Concat(scenario.ObjectsOf<Town>().Where(t => t.Owner == player).Select(t => t.VisitPosition)))
        {
            Visit(start);
        }

        while (open.TryDequeue(out var position))
        {
            if (scenario.ObjectCellAt(position) is { Cell: FootprintCell.Visit, Object: var visited } && scenario.TeleportDestination(visited) is { } exit)
            {
                Visit(exit);
            }

            foreach (var direction in DirectionExtensions.All)
            {
                Visit(position.Step(direction));
            }
        }

        return [.. reached];

        void Visit(MapPosition position)
        {
            // Day one allows enough movement to collect loot and then cross its cleared cell.
            if (MovementRules.CheckGround(scenario, position) == MoveResult.Moved
                && (MovementRules.CheckTile(scenario, position) == MoveResult.Moved
                    || scenario.ObjectCellAt(position) is { Cell: FootprintCell.Adjacent, Object.IsPickup: true })
                && reached.Add(position))
            {
                open.Enqueue(position);
            }
        }
    }
}
