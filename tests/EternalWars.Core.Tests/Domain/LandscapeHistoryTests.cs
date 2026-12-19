using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Tests.Domain;

public class LandscapeHistoryTests
{
    [Theory]
    [InlineData(TerrainType.Sand, Remnant.Wash)]
    [InlineData(TerrainType.Grass, Remnant.Foundation)]
    [InlineData(TerrainType.StoneCircles, Remnant.Procession)]
    [InlineData(TerrainType.CoalMine, Remnant.Dig)]
    [InlineData(TerrainType.CursedLands, Remnant.Battlefield)]
    [InlineData(TerrainType.Snow, Remnant.Camp)]
    public void ScarsAreSparseStableAndRespectLiveApproaches(TerrainType ground, Remnant expected)
    {
        var map = new AdventureMap(77, 77, fill: ground);
        var count = 0;
        MapPosition? example = null;
        for (var y = 0; y < map.Height; y++)
        for (var x = 0; x < map.Width; x++)
        {
            var tile = new MapPosition(x, y);
            var found = LandscapeHistory.At(map, tile, default, false, out var turn, out var offset);
            if (found is null) continue;
            count++;
            if (found == expected) example = tile;
            Assert.Equal(found, LandscapeHistory.At(map, tile, default, false, out var other, out var shift));
            Assert.Equal(offset, shift);
            Assert.Equal(turn, other);
            Assert.Null(LandscapeHistory.At(map, tile, default, true, out _, out _));
            Assert.Null(LandscapeHistory.At(map, tile, new CoverSite { East = CoverEdge.Closed }, false, out _, out _));
            Assert.Null(LandscapeHistory.At(map, tile, new CoverSite { West = CoverEdge.Unexplored }, false, out _, out _));
        }

        Assert.InRange(count, 1, map.Width * map.Height / 20);
        Assert.NotNull(example);
        map.SetRoad(example.Value, RoadType.Dirt);
        Assert.Null(LandscapeHistory.At(map, example.Value, default, false, out _, out _));
        map.SetRoad(example.Value, RoadType.None);
        map.SetRiver(example.Value, RiverType.Clear);
        Assert.Null(LandscapeHistory.At(map, example.Value, default, false, out _, out _));
    }

    [Fact]
    public void OnlyAnExploredShoreCanLightTheObservatory()
    {
        var map = TestWorld.Create("A........B", "..........", "..........", "..........").Map;
        var site = Site(BuiltInMapObjects.Observatory);
        Assert.Null(EnvironmentalMotion.Select(map, site, _ => true));
        map.SetTerrain(new(4, 1), TerrainType.Water);
        Assert.Null(EnvironmentalMotion.Select(map, site, p => p.X < 4));
        Assert.Equal(SiteMechanism.Beacon, EnvironmentalMotion.Select(map, site, _ => true));
    }

    [Fact]
    public void BeaconUpdatesOnlyForNewlyExploredWaterWithinReachOnItsOwnLevel()
    {
        var map = TestWorld.Create("A........B", "..........", "..........", "..........").Map;
        var at = new MapPosition(3, 2);
        map.SetTerrain(new(0, 0), TerrainType.Water);
        map.SetTerrain(new(1, 0), TerrainType.ShallowWater);
        map.SetTerrain(new(6, 3), TerrainType.Water);
        Assert.False(EnvironmentalMotion.RevealsShore(map, at, [new(0, 0), new(6, 3, 1)], _ => throw new InvalidOperationException()));
        Assert.False(EnvironmentalMotion.RevealsShore(map, at, [new(3, 3)], _ => true));
        Assert.False(EnvironmentalMotion.RevealsShore(map, at, [new(1, 0)], _ => false));
        Assert.True(EnvironmentalMotion.RevealsShore(map, at, [new(1, 0)], _ => true));
        Assert.True(EnvironmentalMotion.RevealsShore(map, at, [new(3, 3), new(6, 3)], _ => true));
    }

    [Fact]
    public void IvyBelongsOnlyToUnrestoredMinesOnFertileGround()
    {
        var map = TestWorld.Create("A........B", "..........", "..........", "..........").Map;
        var mine = Site("mine.abandoned.ore");
        Assert.Equal(SiteMechanism.Reclamation, EnvironmentalMotion.Select(map, mine, _ => true));
        Assert.Null(EnvironmentalMotion.Select(map, Site("mine.ore"), _ => true));
        Assert.Null(EnvironmentalMotion.Select(map, Site("deposit.ore"), _ => true));
        Assert.Null(EnvironmentalMotion.Select(map, Site("chest"), _ => true));
        map.SetTerrain(mine.Position, TerrainType.Sand);
        Assert.Null(EnvironmentalMotion.Select(map, mine, _ => true));
        Assert.Equal(0f, EnvironmentalMotion.Regrowth(GameDate.First));
        Assert.Equal(.5f, EnvironmentalMotion.Regrowth(new(15)));
        Assert.Equal(1f, EnvironmentalMotion.Regrowth(new(90)));
    }

    private static KnownObject Site(string id) =>
        new(new MapObjectId(1), BuiltInMapObjects.All.Single(d => d.Id == id), new(1, 1), null);
}
