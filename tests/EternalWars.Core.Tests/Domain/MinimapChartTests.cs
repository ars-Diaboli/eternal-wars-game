using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class MinimapChartTests
{
    [Fact]
    public void PathsCrossAndTurnWithoutConnectingThroughTheFog()
    {
        var state = Create("A....", ".....", ".....", ".....", "....B");
        var map = state.Map;
        for (var i = 1; i <= 3; i++)
        {
            map.SetRoad(new MapPosition(i, 2), RoadType.Gravel);
            map.SetRiver(new MapPosition(2, i), RiverType.Clear);
        }

        map.SetRoad(new MapPosition(3, 3), RoadType.Dirt);
        var cells = Minimap.Build(state, null, 0);
        var survey = new MinimapSurvey(cells, map.Width);
        Assert.Equal(0b01000100, survey.Roads(2, 2)); // East and west. No shortcut across the bend.
        Assert.Equal(0b00010001, survey.Rivers(2, 2));
        cells[13] = cells[13] with { Explored = false };
        Assert.Equal(0b01001000, survey.Roads(2, 2)); // Known diagonal only.
        Assert.Equal(0, survey.Roads(3, 2));
        cells[17] = cells[17] with { Explored = false };
        Assert.Equal(1, survey.Rivers(2, 2));
    }

    [Fact]
    public void UnexploredHeightsCannotCastShadowsAcrossTheFrontier()
    {
        var state = Create("A..", "...", "..B");
        var cells = Minimap.Build(state, null, 0);
        var survey = new MinimapSurvey(cells, state.Map.Width);
        cells[5] = cells[5] with { Height = 10, Explored = false };
        Assert.Equal(1f, survey.Shade(1, 1));
        cells[5] = cells[5] with { Explored = true };
        Assert.InRange(survey.Shade(1, 1), 1.01f, 1.24f);
        Assert.InRange(survey.Shade(2, 1), 0.76f, 1.24f);
    }

    [Fact]
    public void RotatingAcrossEveryBorderKeepsTheTrueIntersectionPoints()
    {
        Span<Vector2> corners = stackalloc Vector2[MinimapFrame.MaxCorners];
        corners[0] = new(5, -2);
        corners[1] = new(12, 5);
        corners[2] = new(5, 12);
        corners[3] = new(-2, 5);
        var count = MinimapFrame.Clip(corners, new(10, 10));

        Assert.Equal(8, count);
        foreach (var corner in corners)
        {
            Assert.InRange(corner.X, -0.001f, 10.001f);
            Assert.InRange(corner.Y, -0.001f, 10.001f);
            Assert.Equal(7f, Math.Abs(corner.X - 5) + Math.Abs(corner.Y - 5), 4);
        }
    }

    [Theory]
    [InlineData(-5, 15, 4)]
    [InlineData(0, 10, 4)]
    [InlineData(11, 15, 0)]
    public void AFullViewFollowsTheMapRimAndAnOffMapViewDisappears(float min, float max, int expected)
    {
        Span<Vector2> corners = stackalloc Vector2[MinimapFrame.MaxCorners];
        corners[0] = new(min, min);
        corners[1] = new(max, min);
        corners[2] = new(max, max);
        corners[3] = new(min, max);
        var count = MinimapFrame.Clip(corners, new(10, 10));

        Assert.Equal(expected, count);
        foreach (var corner in corners[..count])
        {
            Assert.True(corner.X is 0 or 10 && corner.Y is 0 or 10);
        }
    }
}
