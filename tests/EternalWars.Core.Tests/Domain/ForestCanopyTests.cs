using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class ForestCanopyTests
{
    [Fact]
    public void SeparatePiecesShareTheSameCanopyAndReopenTheSameClearing()
    {
        var centre = new MapPosition(5, 6);
        MapPosition[] trees = [centre, centre.Offset(0, -1), centre.Offset(1, 0), centre.Offset(0, 1), centre.Offset(-1, 0)];
        var wood = new ForestCanopy();
        var reverse = new ForestCanopy();
        var growth = new List<float>();
        for (var i = 0; i < trees.Length; i++)
        {
            wood.Plant(trees[i], new MapObjectId(i + 1));
            reverse.Plant(trees[^(i + 1)], new MapObjectId(1));
            growth.Add(wood.Growth(centre).Height);
        }

        Assert.Equal(1f, growth[0]);
        Assert.True(growth[1] < growth[2] && growth[2] < growth[3] && growth[3] < growth[4]);
        Assert.True(growth[4] > 1f);
        Assert.All(trees, t => Assert.Equal(wood.Growth(t), reverse.Growth(t)));

        wood.ClearChanges();
        wood.Remove(trees[4], new MapObjectId(5));
        Assert.Equal(new MapObjectId(1), Assert.Single(wood.Changed));
        Assert.Equal(growth[3], wood.Growth(centre).Height);
        wood.Plant(trees[4], new MapObjectId(6));
        wood.Remove(trees[4], new MapObjectId(5));
        Assert.Equal(growth[4], wood.Growth(centre).Height);
    }

    [Fact]
    public void GrowthUsesOnlyThisViewersKnownTreesOnThisLevel()
    {
        var first = new ForestCanopy();
        var second = new ForestCanopy();
        var root = new MapPosition(31, 8);
        var next = root.Offset(1, 0);
        first.Plant(root, new MapObjectId(1));
        second.Plant(root, new MapObjectId(1));
        first.ClearChanges();
        first.Plant(next, new MapObjectId(2));
        second.Plant(next with { Level = 1 }, new MapObjectId(2));
        Assert.Contains(new MapObjectId(1), first.Changed);
        Assert.True(first.Growth(root).Width < 1f);
        Assert.Equal((1f, 1f), second.Growth(root));
        first.Remove(next, new MapObjectId(2));
        Assert.Equal(second.Growth(root), first.Growth(root));
    }

    [Fact]
    public void WaterOnlyAffectsAnExploredBankWithItsLayerShown()
    {
        var map = new AdventureMap(4, 4);
        var root = new MapPosition(0, 0);
        var east = root.Offset(1, 0);
        map.SetRiver(east, RiverType.Clear);
        Assert.False(ForestCanopy.BesideWater(map, root, true, p => p != east));
        Assert.False(ForestCanopy.BesideWater(map, root, false, _ => true));
        Assert.True(ForestCanopy.BesideWater(map, root, true, p => p == east));
        map.SetRiver(east, RiverType.Lava);
        Assert.False(ForestCanopy.BesideWater(map, root, true, _ => true));
        map.SetTerrain(east, TerrainType.ShallowWater);
        Assert.True(ForestCanopy.BesideWater(map, root, false, _ => true));
        Assert.False(ForestCanopy.BesideWater(map, root, true, _ => false));
    }

    [Fact]
    public void EveryTurnAndMirrorKeepsRootsOnBlockedCells()
    {
        var map = new AdventureMap(16, 16, fill: TerrainType.ForestFloor);
        var row = MapObjectCatalog.Default.Get("scenery.forest.large");
        for (var i = 0; i < 8; i++)
        {
            var orientation = new Orientation(i % 4, i >= 4);
            var shape = row.Footprint.Oriented(orientation);
            var art = SceneryDressing.Of(map, row, new MapPosition(4, 4), shape, orientation);
            Assert.All(art, piece => Assert.Equal('B', shape.Rows[(int)MathF.Round(piece.Y)][(int)MathF.Round(piece.X)]));
            foreach (var (x, y, _) in shape.OccupiedCells)
            {
                Assert.Contains(art, p => p.Model.Role == SceneryRole.Tree && MathF.Abs(p.X - x) <= 0.27f && MathF.Abs(p.Y - y) <= 0.27f);
            }
        }
    }

    [Fact]
    public void SlopingShelfFacesTheDownhillSideOfItsOwnCell()
    {
        var map = new AdventureMap(5, 5, fill: TerrainType.Highlands);
        var tile = new MapPosition(2, 2);
        var rock = Footprint.Obstacle(["B"]);
        map.SetCorner(0, 2, 2, 6);
        map.SetCorner(0, 2, 3, 6);
        var east = Foothill.At(map, tile, rock, 0, 0, true);
        Assert.True(MathF.Sin(east.Turn) > 0.9f);
        Assert.Null(east.Shrub);
        map.SetCorner(0, 3, 2, 12);
        map.SetCorner(0, 3, 3, 12);
        Assert.True(MathF.Sin(Foothill.At(map, tile, rock, 0, 0, true).Turn) < -0.9f);
    }

    [Theory]
    [InlineData(TerrainType.Highlands)]
    [InlineData(TerrainType.Snow)]
    [InlineData(TerrainType.Lava)]
    [InlineData(TerrainType.Subterranean)]
    public void RidgeTapersToLocalScrubWithoutChangingTheMap(TerrainType terrain)
    {
        var map = new AdventureMap(20, 20, fill: terrain);
        var rock = Footprint.Obstacle(["BBB", "BBB", "BBB"]);
        var version = map.Revision;
        var count = 0;
        for (var i = 0; i < 64; i++)
        {
            var origin = new MapPosition(i % 8, i / 8);
            var core = Foothill.At(map, origin, rock, 1, 1, true);
            var corner = Foothill.At(map, origin, rock, 2, 2, true);
            Assert.True(core.Height > corner.Height);
            Assert.Null(core.Shrub);
            Assert.Equal(corner, Foothill.At(map, origin, rock, 2, 2, true));
            if (corner.Shrub is { } shrub)
            {
                Assert.True(shrub.Suits(terrain));
                count++;
            }
        }

        Assert.Equal(version, map.Revision);
        if (terrain is TerrainType.Lava or TerrainType.Subterranean)
        {
            Assert.Equal(0, count);
        }
        else
        {
            Assert.InRange(count, 1, 32);
        }
    }
}
