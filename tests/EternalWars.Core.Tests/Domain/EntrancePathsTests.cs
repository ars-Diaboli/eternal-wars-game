using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Tests.Domain;

public class EntrancePathsTests
{
    private static AdventureMap Clearing() => TestWorld.Create(
        "A..........", "...........", "...........", "...........", "...........", "...........", "...........", "...........", "..........B").Map;

    private static Doorway Site(string type, int x, int y) => Doorway.Site(
        new KnownObject(new(1), MapObjectCatalog.Default.Get(type), new MapPosition(x, y), null), Vector2.UnitY)!.Value;

    private static IReadOnlyList<EntrancePath> Paths(AdventureMap map, Doorway door) => new EntrancePaths(map, door, _ => true, _ => true, _ => null).Trace();

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, 2)]
    public void TheWagonTrackStartsAtTheMinesEntranceAndDoesNotPaintARoad(bool legacy, int y)
    {
        var map = Clearing();
        var definition = MapObjectCatalog.Default.Get("mine.ore");
        var mine = Doorway.Site(new KnownObject(new(1), legacy ? BuiltInMapObjects.Legacy(definition) : definition,
            new MapPosition(4, 1), null), Vector2.UnitY)!.Value;
        map.SetRoad(new(5, 6), RoadType.Gravel);
        var track = Assert.Single(Paths(map, mine));
        Assert.Equal(new Vector2(5, y), track.Start);
        Assert.Equal(PathCurves.BendRoad(new(5, 6)), track.End);
        Assert.True(track.Wheels);
        Assert.Equal(RoadType.None, map.GetRoad(new(5, 4)));
        Assert.Equal(track, Assert.Single(Paths(map, mine)));
    }

    [Fact]
    public void TheTownFlareFollowsOnlyKnownExitsAndIsWiderThanAStorefront()
    {
        var map = Clearing();
        var gate = Site("town.haven", 2, 0);
        TestWorldRoad(map, 6);
        Assert.Equal(3, Paths(map, gate).Count);
        var visible = new EntrancePaths(map, gate, p => p.X <= 5, _ => true, _ => null).Trace();
        Assert.Equal(2, visible.Count);
        Assert.True(visible[0].StartRadius > Site("marketplace", 4, 1).Radius);
        Assert.True(visible[1].StartRadius > visible[1].EndRadius);
        Assert.True(visible[1].End.X < 5);
    }

    [Fact]
    public void RoadsBehindTheDoorDoNotPullATrackThroughTheBuilding()
    {
        var map = Clearing();
        var door = Doorway.Hamlet(new(4, 4), -Vector2.UnitX, 0);
        map.SetRoad(new(5, 4), RoadType.Dirt);
        Assert.Empty(Paths(map, door));
        map.SetRoad(new(1, 4), RoadType.Dirt);
        Assert.Equal(PathCurves.BendRoad(new(1, 4)), Assert.Single(Paths(map, door)).End);
    }

    [Fact]
    public void ASharedWalkBowsOutInFrontOfTheDoorsAndDisappearsWhenTheYardIsBlocked()
    {
        var map = Clearing();
        var west = Site("marketplace", 2, 2);
        var east = Site("marketplace", 6, 2);
        Doorway? Other(MapPosition p) => p == east.Tile ? east : null;
        var path = Assert.Single(new EntrancePaths(map, west, _ => true, p => p != east.Tile, Other).Trace());
        Assert.Equal(east.Point, path.End);
        Assert.True(path.At(.5f).Y > west.Point.Y + .5f);
        Assert.Empty(new EntrancePaths(map, west, _ => true, p => p.X != 5, Other).Trace());
        Assert.Empty(new EntrancePaths(map, west, p => p.X < 6, _ => true, Other).Trace());
    }

    [Fact]
    public void TheLaneClearsBothWallsEvenWhenTheShopsTurnAwayFromOneAnother()
    {
        var west = Site("tavern", 2, 2) with { Facing = Vector2.Normalize(new Vector2(-.26f, 1)) };
        var east = Site("marketplace", 6, 2) with { Facing = Vector2.Normalize(new Vector2(.26f, 1)) };
        bool Open(MapPosition tile) => tile == west.Tile || tile.Y > 3;
        var paths = new EntrancePaths(Clearing(), west, _ => true, Open, p => p == east.Tile ? east : null).Trace();
        Assert.Equal(east.Point, Assert.Single(paths).End);
    }

    [Fact]
    public void ASteepDropOrAnUnexploredDoorLeavesNoTrace()
    {
        var map = Clearing();
        var door = Site("tavern", 4, 1);
        TestWorldRoad(map, 5);
        Assert.Empty(new EntrancePaths(map, door, p => p != door.Tile, _ => true, _ => null).Trace());
        for (var x = 0; x <= map.Width; x++)
        {
            map.SetCorner(0, x, 4, 20);
            map.SetCorner(0, x, 5, 20);
        }

        Assert.Empty(Paths(map, door));
    }

    [Fact]
    public void NoRoadCanBeInferredAcrossUnexploredGroundBlockedTilesOrWater()
    {
        var map = Clearing();
        var door = Site("marketplace", 4, 1);
        TestWorldRoad(map, 5);
        Assert.NotEmpty(Paths(map, door));
        Assert.Empty(new EntrancePaths(map, door, p => p.Y != 4, _ => true, _ => null).Trace());
        Assert.Empty(new EntrancePaths(map, door, _ => true, p => p.Y != 4, _ => null).Trace());
        Assert.Empty(new EntrancePaths(map, door, _ => true, p => p != door.Tile, _ => null).Trace());
        for (var x = 0; x < map.Width; x++)
        {
            map.SetRiver(new(x, 4), RiverType.Clear);
        }

        Assert.Empty(Paths(map, door));
        for (var x = 0; x < map.Width; x++)
        {
            map.SetRiver(new(x, 4), RiverType.None);
            map.SetTerrain(new(x, 4), TerrainType.ShallowWater);
        }

        Assert.Empty(Paths(map, door));
    }

    [Fact]
    public void OverlappingTracksHaveStableCoverageAtTheMapEdgeInEitherOrder()
    {
        const int width = 4 * EntrancePath.Samples;
        var first = new byte[width * width];
        var second = new byte[first.Length];
        var cart = new EntrancePath(new(0, 0), new(1, 0), new(3, 0), .35f, .29f, true);
        var lane = new EntrancePath(new(2, 0), new(2, 1), new(3, 3), .2f, .2f, false);
        cart.Paint(first, width);
        lane.Paint(first, width);
        lane.Paint(second, width);
        cart.Paint(second, width);
        Assert.Equal(first, second);
        Assert.Contains(first, b => b > 200);
        Assert.Equal(0, first[^width]);
    }

    private static void TestWorldRoad(AdventureMap map, int y)
    {
        for (var x = 0; x < map.Width; x++)
        {
            map.SetRoad(new MapPosition(x, y), RoadType.Dirt);
        }
    }
}
