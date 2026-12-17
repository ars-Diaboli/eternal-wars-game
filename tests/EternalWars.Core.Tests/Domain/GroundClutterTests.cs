using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The ground clutter the views scatter (RMG-20, ADR-425).</summary>
public class GroundClutterTests
{
    [Fact]
    public void ATile_AlwaysShowsTheSamePieces_AndTheyStayOnTheTile()
    {
        var map = new AdventureMap(64, 64, levels: 2);
        foreach (var position in map.Positions(0).Concat(map.Positions(1)))
        {
            var pieces = GroundClutter.On(map, position);
            Assert.Equal(pieces, GroundClutter.On(map, position));
            Assert.InRange(pieces.Count, 0, GroundClutter.MaxPerTile);
            Assert.All(pieces, p =>
            {
                Assert.InRange(p.X, -GroundClutter.Spread, GroundClutter.Spread);
                Assert.InRange(p.Y, -GroundClutter.Spread, GroundClutter.Spread);
                Assert.InRange(p.Turn, 0f, 1f);
                Assert.InRange(p.Scale, 0.45f, 1.65f);
                Assert.InRange(p.Shade, 0f, 1f);
            });
        }
    }

    [Fact]
    public void NeighbouringTilesAndLevels_Differ()
    {
        var map = new AdventureMap(32, 32, levels: 2);
        var surface = map.Positions(0).Select(p => GroundClutter.On(map, p)).ToList();
        var below = map.Positions(1).Select(p => GroundClutter.On(map, p)).ToList();
        var held = surface.Where(p => p.Count > 0).ToList(); // many tiles hold none, and those are alike
        Assert.True(held.Distinct(new PiecesComparer()).Count() > held.Count / 2);
        Assert.NotEqual(surface.SelectMany(p => p), below.SelectMany(p => p));
    }

    [Theory]
    [InlineData(TerrainType.Grass, 0.56)]
    [InlineData(TerrainType.Sand, 0.24)]
    [InlineData(TerrainType.Ice, 0.12)]
    public void ATerrain_HoldsItsShareOfPieces_OfItsOwnKinds(TerrainType terrain, double perTile)
    {
        var map = new AdventureMap(96, 96, fill: terrain);
        var pieces = map.Positions(0).SelectMany(p => GroundClutter.On(map, p)).ToList();
        Assert.InRange(pieces.Count / (double)(96 * 96), perTile * 0.93, perTile * 1.07);
        var kinds = GroundClutter.Look(terrain)!.Value.Kinds.Select(k => k.Kind).ToHashSet();
        Assert.All(pieces, p => Assert.Contains(p.Kind, kinds));
        Assert.Equal(kinds, pieces.Select(p => p.Kind).ToHashSet()); // every kind of the terrain shows somewhere
    }

    [Fact]
    public void Swamps_GrowReeds_AndCursedLands_Bones()
    {
        var swamp = new AdventureMap(48, 48, fill: TerrainType.Swamp);
        var cursed = new AdventureMap(48, 48, fill: TerrainType.CursedLands);
        var inSwamp = swamp.Positions(0).SelectMany(p => GroundClutter.On(swamp, p)).ToList();
        var inCursed = cursed.Positions(0).SelectMany(p => GroundClutter.On(cursed, p)).ToList();
        Assert.True(inSwamp.Count(p => p.Kind == ClutterKind.Reed) > inSwamp.Count / 2);
        Assert.True(inCursed.Count(p => p.Kind == ClutterKind.Bone) > inCursed.Count / 3);
    }

    [Theory]
    [InlineData(TerrainType.Water)]
    [InlineData(TerrainType.Rock)]
    public void WaterAndRock_HaveNone(TerrainType terrain)
    {
        var map = new AdventureMap(32, 32, fill: terrain);
        Assert.All(map.Positions(0), p => Assert.Empty(GroundClutter.On(map, p)));
    }

    [Fact]
    public void RoadsRiversObjectsAndTilesOffTheMap_HaveNone()
    {
        var map = new AdventureMap(32, 32);
        var full = map.Positions(0).Where(p => GroundClutter.On(map, p).Count > 0).Take(3).ToList();
        map.SetRoad(full[0], RoadType.Dirt);
        map.SetRiver(full[1], RiverType.Clear);
        Assert.Empty(GroundClutter.On(map, full[0]));
        Assert.Empty(GroundClutter.On(map, full[1]));
        Assert.Empty(GroundClutter.On(map, full[2], occupied: true));
        Assert.NotEmpty(GroundClutter.On(map, full[2]));
        Assert.Empty(GroundClutter.On(map, new MapPosition(-1, 3)));
        Assert.Empty(GroundClutter.On(map, new MapPosition(3, 3, 1)));
    }

    [Fact]
    public void RepaintingATile_ChangesItsKinds_NotWhereThePiecesStand()
    {
        var map = new AdventureMap(32, 32);
        var before = map.Positions(0).ToDictionary(p => p, p => GroundClutter.On(map, p));
        foreach (var position in map.Positions(0))
        {
            map.SetTerrain(position, TerrainType.Swamp);
        }

        // A swamp holds a little less than grass: each of its pieces stands where one stood on the grass, turned and sized alike.
        foreach (var (position, pieces) in before)
        {
            Assert.All(GroundClutter.On(map, position), a =>
                Assert.Contains(pieces, b => b.X == a.X && b.Y == a.Y && b.Turn == a.Turn && b.Scale == a.Scale));
        }

        Assert.Contains(map.Positions(0), p => GroundClutter.On(map, p).Any(a => a.Kind == ClutterKind.Reed));
    }

    private sealed class PiecesComparer : IEqualityComparer<IReadOnlyList<ClutterPiece>>
    {
        public bool Equals(IReadOnlyList<ClutterPiece>? x, IReadOnlyList<ClutterPiece>? y) => x!.SequenceEqual(y!);

        public int GetHashCode(IReadOnlyList<ClutterPiece> pieces) => pieces.Aggregate(17, (h, p) => (h * 31) + p.GetHashCode());
    }
}
