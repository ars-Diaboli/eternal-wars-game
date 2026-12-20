using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class CoverSiteTests
{
    [Fact]
    public void FordAndWoodland_RespectExplorationAndLayerVisibility()
    {
        var map = TestWorld.Create("A......B", "........", "........").Map;
        var p = new MapPosition(3, 1);
        var ford = p.Offset(-1, 0);
        var tree = p.Offset(1, 0);
        var occupied = new Dictionary<MapPosition, int> { [tree] = 1 };
        var scenery = new Dictionary<MapPosition, CoverEdge> { [tree] = CoverEdge.Woods };
        map.SetRoad(ford, RoadType.Dirt);
        map.SetRiver(ford, RiverType.Muddy);
        var known = CoverSite.At(map, p, occupied, scenery);
        Assert.Equal(CoverEdge.Road | CoverEdge.FreshWater | CoverEdge.Closed, known.West);
        Assert.Equal(CoverEdge.Woods | CoverEdge.Closed, known.East);
        var hidden = CoverSite.At(map, p, occupied, scenery, tile => tile == p);
        Assert.Equal(CoverEdge.Unexplored | CoverEdge.Closed, hidden.Edges);
        var layers = CoverSite.At(map, p, occupied, scenery, roads: false, rivers: false, showScenery: false);
        Assert.Equal(CoverEdge.None, layers.West);
        Assert.Equal(CoverEdge.Closed, layers.East);
        map.SetRiver(ford, RiverType.Lava);
        Assert.Equal(CoverEdge.Road | CoverEdge.Closed, CoverSite.At(map, p, occupied, scenery).West);
    }

    [Fact]
    public void AUniformSlope_ReportsItsDownhillDirectionAndNoHollow()
    {
        var map = TestWorld.Create("A......B", "........", "........").Map;
        for (var y = 0; y <= map.Height; y++)
        {
            for (var x = 0; x <= map.Width; x++)
            {
                map.SetCorner(0, x, y, x * 2);
            }
        }

        var tile = new MapPosition(4, 1);
        var occupied = new Dictionary<MapPosition, int>();
        var scenery = new Dictionary<MapPosition, CoverEdge>();
        var slope = CoverSite.At(map, tile, occupied, scenery);
        Assert.Equal(-1f, slope.DownX);
        Assert.Equal(0f, slope.DownY);
        Assert.Equal(0.25f, slope.Slope);
        Assert.Equal(0f, slope.Relief);
        var unknown = CoverSite.At(map, tile, occupied, scenery, p => p == tile);
        Assert.Equal(0f, unknown.Slope);
        Assert.Equal(0f, unknown.Relief);
    }

    [Fact]
    public void EverySpecialistPiece_HasOneHabitatAndKelpNeedsAShore()
    {
        var terrainOf = new Dictionary<LocalDetail, TerrainType>();
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            foreach (var site in new[] { default(CoverSite), new CoverSite { North = CoverEdge.Shore } })
            {
                for (var i = 0; i < 100; i++)
                {
                    var piece = new ClutterPiece(ClutterKind.Pebbles, 0, 0, 0, 1, i / 100f);
                    if (LocalScatter.Pick(terrain, site, piece) is { } detail)
                    {
                        terrainOf.TryAdd(detail, terrain);
                        Assert.Equal(terrainOf[detail], terrain);
                        if (detail == LocalDetail.Kelp)
                        {
                            Assert.Equal(CoverEdge.Shore, site.Edges);
                        }
                    }
                }
            }
        }

        Assert.Equal(Enum.GetValues<LocalDetail>().Length, terrainOf.Count);
        Assert.Equal(TerrainType.Snow, terrainOf[LocalDetail.SnowStems]);
        Assert.Equal(TerrainType.Subterranean, terrainOf[LocalDetail.CaveShelf]);
        Assert.Equal(TerrainType.Sand, terrainOf[LocalDetail.DesertBloom]);
        Assert.Equal(TerrainType.CoalMine, terrainOf[LocalDetail.RustSeam]);
        Assert.Equal(TerrainType.Snow, terrainOf[LocalDetail.WinterBerries]);
        Assert.Equal(TerrainType.Ice, terrainOf[LocalDetail.FrozenReeds]);
        Assert.Equal(TerrainType.CoalMine, terrainOf[LocalDetail.SootGrass]);
        Assert.Equal(TerrainType.Lava, terrainOf[LocalDetail.AshRosette]);
        Assert.Equal(TerrainType.Subterranean, terrainOf[LocalDetail.CaveMoss]);
        Assert.Equal(TerrainType.StoneCircles, terrainOf[LocalDetail.Crowberry]);
    }

    [Fact]
    public void ReedsFreezeOnlyBesideKnownWaterAndBerriesPreferShelter()
    {
        var map = TestWorld.Create("A..B", "....").Map;
        var tile = new MapPosition(1, 0, 0);
        map.SetTerrain(tile, TerrainType.Ice);
        map.SetTerrain(tile.Offset(1, 0), TerrainType.ShallowWater);
        var seen = CoverSite.At(map, tile, new Dictionary<MapPosition, int>(), new Dictionary<MapPosition, CoverEdge>(), _ => true);
        var unseen = CoverSite.At(map, tile, new Dictionary<MapPosition, int>(), new Dictionary<MapPosition, CoverEdge>(), p => p == tile);
        var piece = new ClutterPiece(ClutterKind.Pebbles, 0, 0, 0, 1, .2f);
        Assert.Equal(LocalDetail.FrozenReeds, LocalScatter.Pick(TerrainType.Ice, seen, piece));
        Assert.Equal(LocalDetail.Rime, LocalScatter.Pick(TerrainType.Ice, unseen, piece));
        Assert.Equal(LocalDetail.WinterBerries, LocalScatter.Pick(TerrainType.Snow, new CoverSite { East = CoverEdge.Stone }, piece));
        Assert.Equal(LocalDetail.SnowStems, LocalScatter.Pick(TerrainType.Snow, default, piece));
    }

    [Fact]
    public void FlightsAreSparseRepeatableAndMatchThePlantCommunity()
    {
        var counts = new int[3];
        var rows = Enumerable.Repeat(new string('.', 32), 32).ToArray();
        rows[0] = "A" + new string('.', 30) + "B";
        foreach (var p in TestWorld.Create(rows).Map.Positions(0))
        {
            var butterfly = MeadowMotion.Flight(p, TerrainType.Grass, Habitat.Flowers, ClutterKind.Flower);
            Assert.Equal(butterfly, MeadowMotion.Flight(p, TerrainType.Grass, Habitat.Flowers, ClutterKind.Flower));
            Assert.Null(MeadowMotion.Flight(p, TerrainType.Grass, Habitat.Flowers, ClutterKind.Pebbles));
            Assert.Null(MeadowMotion.Flight(p, TerrainType.Grass, Habitat.Plain, ClutterKind.Flower));
            Assert.Null(MeadowMotion.Flight(p, TerrainType.Ice, Habitat.Frost, ClutterKind.Tuft));
            if (butterfly == FlightKind.Butterfly) counts[0]++;
            if (MeadowMotion.Flight(p, TerrainType.ForestFloor, Habitat.Litter, ClutterKind.Tuft) == FlightKind.Leaf) counts[1]++;
            if (MeadowMotion.Flight(p, TerrainType.Swamp, Habitat.Bank, ClutterKind.Reed) == FlightKind.Midge) counts[2]++;
        }

        Assert.All(counts, n => Assert.InRange(n, 30, 250));
        var floating = GroundCover.Models(TerrainType.ShallowWater, ClutterKind.Reed).Where(MeadowMotion.Floats);
        Assert.Equal(6, floating.Count());
        Assert.DoesNotContain(GroundCover.Models(TerrainType.Swamp, ClutterKind.Reed), MeadowMotion.Floats);
    }

    [Fact]
    public void IntertidalPlants_StayOnTheirOwnSideOfAnExploredShore()
    {
        var map = new AdventureMap(64, 2, fill: TerrainType.Beach);
        var occupied = new Dictionary<MapPosition, int>();
        var scenery = new Dictionary<MapPosition, CoverEdge>();
        var pieces = new CommunityPiece[GroundClutter.MaxPerTile];
        var beach = new HashSet<LocalDetail?>();
        var shallows = new HashSet<string?>();
        for (var x = 0; x < map.Width; x++)
        {
            map.SetTerrain(new MapPosition(x, 1), TerrainType.ShallowWater);
        }

        foreach (var tile in map.Positions(0))
        {
            var site = CoverSite.At(map, tile, occupied, scenery);
            var count = PlantCommunities.Scatter(map, tile, site, PlantCommunities.At(map, tile, site), pieces);
            foreach (var item in pieces.AsSpan(0, count))
            {
                if (tile.Y == 0)
                {
                    beach.Add(item.Detail);
                }
                else
                {
                    shallows.Add(item.Model);
                }
            }

            var inland = CoverSite.At(map, tile, occupied, scenery, p => p.Y == tile.Y);
            Assert.Equal(CoverEdge.None, inland.Edges & (tile.Y == 0 ? CoverEdge.Shore : CoverEdge.Beach));
        }

        Assert.True(beach.SetEquals([LocalDetail.Kelp, LocalDetail.ShellDrift]));
        Assert.True(shallows.SetEquals(["clutter_bladderwrack", "clutter_mussel_bed"]));
    }

    [Fact]
    public void Vines_CannotRevealAnUnexploredRoad()
    {
        var map = new AdventureMap(32, 32, fill: TerrainType.ForestFloor);
        var occupied = new Dictionary<MapPosition, int>();
        var points = new Vector2[GroundCover.MaxPoints];
        var root = map.Positions(0).First(tile => GroundCover.Vine(map, tile, occupied, points) > 10);
        var n = GroundCover.Vine(map, root, occupied, points, p => p == root);
        var original = points[..n];
        Assert.True(n < 11);
        foreach (var tile in map.Positions(0).Where(tile => tile != root))
        {
            map.SetRoad(tile, RoadType.Dirt);
        }

        Assert.Equal(n, GroundCover.Vine(map, root, occupied, points, p => p == root));
        Assert.Equal(original, points[..n]);
    }
}
