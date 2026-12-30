using System.Numerics;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using static EternalWars.Core.Domain.Presentation.GroundTriangulation;

namespace EternalWars.Core.Tests.Domain;

public class GroundTriangulationTests
{
    private static Sample Point(float x, float z, float y = 0) => new(new Vector3(x, y, z), Vector3.UnitY);
    private static readonly Sample A = Point(0, 0), B = Point(1, 0), C = Point(0, 1), D = Point(1, 1);
    private static readonly Sample Centre = Point(0.5f, 0.5f);

    [Fact]
    public void TheBetterDiagonalMustMeetBothErrorLimits()
    {
        Assert.Equal(Split.TopLeftToBottomRight, Choose(A, B, C, D, Point(0.5f, 0.5f, 0.010f), -1));
        Assert.Equal(Split.Fan, Choose(A, B, C, D, Point(0.5f, 0.5f, 0.0101f), -1));
        Assert.Equal(Split.TopRightToBottomLeft, Choose(Point(0, 0, 0.03f), B, C, D, Centre, -1));
        var tilted = Centre with { Normal = Vector3.Normalize(new Vector3(0.08f, 1, 0)) };
        Assert.Equal(Split.Fan, Choose(A, B, C, D, tilted, -1));
    }

    [Fact]
    public void KeepShoreProfilesAndSteepFacesEvenWhenTheCentreMatches()
    {
        Assert.Equal(Split.Fan, Choose(A, B, C, D, Centre, -0.125f));
        Assert.Equal(Split.Fan, Choose(A, B, C with { Coast = true }, D, Centre, -1));
        Assert.Equal(Split.Fan, Choose(A, B, C, D with { Normal = Vector3.UnitX }, Centre, -1));
        Assert.Equal(Split.Fan, Choose(Point(0, 0, 0.4f), B, C, D, Centre, -1));
    }

    [Fact]
    public void PaintAndUndoAtUnchangedHeightsInvalidateOnlyTheAffectedChunk()
    {
        var map = TestWorld.Create("rrr", "rrr").Map;
        var grid = new GroundTriangulation(map, 0);
        Assert.True(grid.Refresh(0, 0, 2));
        Assert.True(grid.Refresh(2, 0, 2));
        Assert.False(grid.Refresh(2, 0, 2));
        Assert.True(grid.IsPlain(2, 1));

        map.SetRoad(new(2, 1), RoadType.Dirt);
        Check(false);
        map.SetRoad(new(2, 1), RoadType.None);
        Check(true);
        map.SetRiver(new(2, 1), RiverType.Muddy);
        Check(false);
        map.SetRiver(new(2, 1), RiverType.None);
        Check(true);
        foreach (var terrain in new[] { TerrainType.Rock, TerrainType.Water, TerrainType.ShallowWater })
        {
            map.SetTerrain(new(2, 1), terrain);
            Check(false);
            map.SetTerrain(new(2, 1), TerrainType.Rough);
            Check(true);
        }

        void Check(bool plain)
        {
            Assert.False(grid.Refresh(0, 0, 2));
            Assert.True(grid.Refresh(2, 0, 2));
            Assert.Equal(plain, grid.IsPlain(2, 1));
            Assert.False(grid.Refresh(2, 0, 2));
        }
    }
}
