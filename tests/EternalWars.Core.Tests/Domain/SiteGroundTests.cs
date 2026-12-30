using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Tests.Domain;

public class SiteGroundTests
{
    private static AdventureMap Clearing() => TestWorld.Create(
        "A........", ".........", ".........", ".........", ".........", ".........", ".........", ".........", "........B").Map;

    private static KnownObject Known(string id) => new(new(1), MapObjectCatalog.Default.Get(id), new(3, 3), null);

    [Fact]
    public void EverySiteHasAFootingOrALooseMark()
    {
        foreach (var definition in BuiltInMapObjects.All.Append(BuiltInMapObjects.LegacyVerticalCombatPlace))
        {
            var known = new KnownObject(new(1), definition, new(3, 3), null);
            var door = Doorway.Site(known, Vector2.UnitY);
            var treatment = SiteGrounding.For(definition);
            if (definition.Kind is MapObjectKind.Scenery or MapObjectKind.Monster)
            {
                Assert.Equal(SiteGround.None, treatment);
                Assert.Empty(SiteVerge.Walls(known));
                Assert.False(door?.Worn ?? false);
            }
            else if (definition.IsPickup || definition.Kind == MapObjectKind.PandorasBox)
            {
                Assert.Equal(SiteGround.Loose, treatment);
                Assert.Null(door);
                Assert.Empty(SiteVerge.Walls(known));
            }
            else
            {
                Assert.Equal(SiteGround.Foundation, treatment);
                Assert.NotNull(door);
                Assert.True(door.Value.Worn, definition.Id);
                Assert.Equal(known.VisitPosition, door.Value.Tile);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BothDwellingSizesWearTheApproachAndKeepTheVergeBesideIt(bool small)
    {
        var known = Known(BuiltInMapObjects.Dwelling);
        if (small) known = known with { Definition = BuiltInMapObjects.SmallDwelling(known.Definition) };
        Assert.True(known.Footprint.IsAdjacent);
        Assert.Equal(small ? 2 : 3, known.Footprint.Width);
        Assert.Equal(SiteGround.Foundation, SiteGrounding.For(known.Definition));
        var door = Doorway.Site(known, Vector2.UnitY)!.Value;
        Assert.True(door.Worn);
        Assert.Equal(new MapPosition(4, 4), door.Tile);
        var path = Assert.Single(new EntrancePaths(Clearing(), door, _ => true, _ => true, _ => null).Approaches());
        Assert.Equal(door.Point, path.Start);
        Assert.True(path.Fades && path.End.Y > door.Point.Y);
        var walls = SiteVerge.Walls(known).ToDictionary(w => w.Tile, w => w.Verge);
        foreach (var y in new[] { 3, 4 })
        {
            Assert.Equal(new SiteVerge(-1, 0), walls[new(3, y)]);
            Assert.Equal(new SiteVerge(1, 0), walls[new(small ? 4 : 5, y)]);
        }
        if (!small) Assert.False(walls.ContainsKey(door.Tile));
    }

    [Fact]
    public void MirroredAndSingleCellSitesHaveAFadingSillOnlyOnOpenKnownLand()
    {
        var map = Clearing();
        foreach (var known in new[] { Known("tavern") with { Orientation = new(0, true) }, Known("combat-place") })
        {
            var door = Doorway.Site(known, Vector2.UnitY)!.Value;
            Assert.Equal(3, door.Tile.X);
            var next = door.Tile.Offset(0, 1);
            var path = Assert.Single(new EntrancePaths(map, door, _ => true, _ => true, _ => null).Approaches());
            Assert.True(path.Fades);
            Assert.Equal(door.Point, path.Start);
            Assert.InRange(path.End.Y - path.Start.Y, .5f, 1f);
            Assert.Empty(new EntrancePaths(map, door, p => p != next, _ => true, _ => null).Approaches());
            Assert.Empty(new EntrancePaths(map, door, _ => true, p => p != next, _ => null).Approaches());
            Assert.Empty(new EntrancePaths(map, door, _ => true, p => p != door.Tile, _ => null).Approaches());
            map.SetRiver(next, RiverType.Clear);
            Assert.Empty(new EntrancePaths(map, door, _ => true, _ => true, _ => null).Approaches());
            map.SetRiver(next, RiverType.None);
            Assert.Equal(RoadType.None, map.GetRoad(next));
        }
    }

    [Fact]
    public void BothSidesOfATurnedGateFollowTheOpenLane()
    {
        var map = Clearing();
        var gate = Known(BuiltInMapObjects.QuestGate) with { Orientation = new(1) };
        var door = Doorway.Site(gate, -Vector2.UnitX)!.Value;
        var posts = SiteVerge.Walls(gate).ToDictionary(w => w.Tile, w => w.Verge);
        Assert.Equal(new SiteVerge(0, -1), posts[new(3, 3)]);
        Assert.Equal(new SiteVerge(0, 1), posts[new(3, 5)]);
        Assert.False(posts.ContainsKey(door.Tile));
        map.SetRoad(new(1, 4), RoadType.Dirt);
        var paths = new EntrancePaths(map, door, _ => true, p => !posts.ContainsKey(p), _ => null).Approaches();
        Assert.Equal(2, paths.Count);
        Assert.Equal(PathCurves.BendRoad(new(1, 4)), paths[0].End);
        Assert.True(paths[1].Fades && paths[1].End.X > door.Point.X);
    }

    [Fact]
    public void WagonRutsLeaveACentreAndKeepNonSiteWearOutOfTheSiteMask()
    {
        const int width = 4 * EntrancePath.Samples;
        var pixels = new byte[width * width * 2];
        var track = new EntrancePath(new(1, 0), new(1, 1), new(1, 3), .41f, .34f, true);
        var lane = new EntrancePath(new(0, 2), new(1, 2), new(3, 2), .23f, .23f, false);
        track.Paint(pixels, width, 2, true);
        var row = pixels.AsSpan(2 * 8 * width, width * 2);
        Assert.True(row[21] > row[23] && row[27] > row[25]);
        var before = pixels.ToArray();
        lane.Paint(pixels, width, 2);
        Assert.NotEqual(before, pixels);
        for (var i = 1; i < pixels.Length; i += 2)
        {
            Assert.Equal(before[i], pixels[i]);
            Assert.True(pixels[i - 1] >= pixels[i]);
        }
    }

    [Theory]
    [InlineData(TerrainType.Swamp, true)]
    [InlineData(TerrainType.Sand, true)]
    [InlineData(TerrainType.ForestFloor, true)]
    [InlineData(TerrainType.Snow, false)]
    [InlineData(TerrainType.Lava, false)]
    public void WallPlantsUseKnownDryMarginsAndLeaveTheDoorOpen(TerrainType terrain, bool growth)
    {
        var map = Clearing();
        var tile = new MapPosition(3, 4);
        var wall = SiteVerge.Walls(Known("tavern")).Single(w => w.Tile == tile).Verge;
        var other = tile.Offset(-1, 0);
        map.SetTerrain(tile, terrain);
        var occupied = new Dictionary<MapPosition, int> { [tile] = 1 };
        var plants = new SiteVerge.Plant[SiteVerge.MaxPlants];
        var count = wall.Scatter(map, tile, occupied, null, plants);
        Assert.Equal(growth, count > 0);
        Assert.All(plants.Take(count), plant => Assert.InRange(plant.X, tile.X - .5f, tile.X - .3f));
        var again = new SiteVerge.Plant[SiteVerge.MaxPlants];
        Assert.Equal(count, wall.Scatter(map, tile, occupied, null, again));
        Assert.Equal(plants, again);
        Assert.Equal(0, wall.Scatter(map, tile, occupied, p => p != other, plants));
        occupied[other] = 1;
        Assert.Equal(0, wall.Scatter(map, tile, occupied, null, plants));
        occupied.Remove(other);
        map.SetRoad(other, RoadType.Dirt);
        Assert.Equal(0, wall.Scatter(map, tile, occupied, null, plants));
    }
}
