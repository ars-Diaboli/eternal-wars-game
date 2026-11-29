using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Which way a road or a river runs out of a tile, for drawing it as a strip (ADR-428).</summary>
public class PathLinksTests
{
    private const int N = 1 << 0, NE = 1 << 1, E = 1 << 2, SE = 1 << 3, S = 1 << 4, SW = 1 << 5, W = 1 << 6, NW = 1 << 7;

    /// <summary>A map whose <c>#</c> tiles have a dirt road (and, with <paramref name="river"/>, a clear river instead).</summary>
    private static AdventureMap Map(bool river, params string[] rows)
    {
        var map = new AdventureMap(rows[0].Length, rows.Length);
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == '#')
                {
                    if (river)
                    {
                        map.SetRiver(new MapPosition(x, y, 0), RiverType.Clear);
                    }
                    else
                    {
                        map.SetRoad(new MapPosition(x, y, 0), RoadType.Dirt);
                    }
                }
            }
        }

        return map;
    }

    [Fact]
    public void AStraightRoad_LinksBothWays_AndItsEndsOneWay()
    {
        var map = Map(false, ".....", ".###.", ".....");
        Assert.Equal(E, PathLinks.Roads(map, new MapPosition(1, 1, 0)));
        Assert.Equal(E | W, PathLinks.Roads(map, new MapPosition(2, 1, 0)));
        Assert.Equal(W, PathLinks.Roads(map, new MapPosition(3, 1, 0)));
        Assert.True(PathLinks.IsStraight(E | W));
        Assert.False(PathLinks.IsStraight(E));
    }

    [Fact]
    public void ACorner_IsAnL_NotATriangle()
    {
        var map = Map(false, "##", ".#");
        Assert.Equal(E, PathLinks.Roads(map, new MapPosition(0, 0, 0)));
        Assert.Equal(W | S, PathLinks.Roads(map, new MapPosition(1, 0, 0)));
        Assert.Equal(N, PathLinks.Roads(map, new MapPosition(1, 1, 0)));
        Assert.False(PathLinks.IsStraight(W | S));
    }

    [Fact]
    public void DiagonalSteps_LinkDiagonally_BothWays()
    {
        var map = Map(true, "#..", ".#.", "..#");
        Assert.Equal(SE, PathLinks.Rivers(map, new MapPosition(0, 0, 0)));
        Assert.Equal(SE | NW, PathLinks.Rivers(map, new MapPosition(1, 1, 0)));
        Assert.Equal(NW, PathLinks.Rivers(map, new MapPosition(2, 2, 0)));
        Assert.True(PathLinks.IsStraight(SE | NW));

        var other = Map(true, "..#", ".#.", "#..");
        Assert.Equal(NE | SW, PathLinks.Rivers(other, new MapPosition(1, 1, 0)));
    }

    [Fact]
    public void ALoneTile_HasNoLinks_AndATileWithoutAPath_None()
    {
        var map = Map(false, "...", ".#.", "...");
        Assert.Equal(0, PathLinks.Roads(map, new MapPosition(1, 1, 0)));
        Assert.Equal(0, PathLinks.Roads(map, new MapPosition(0, 0, 0)));
        Assert.Equal(0, PathLinks.Rivers(map, new MapPosition(1, 1, 0)));
    }

    [Fact]
    public void Links_AreSymmetric_AndKindsLinkToEachOther()
    {
        var map = Map(false, "#.#..", "##.#.", "..###", "#.#.#");
        map.SetRoad(new MapPosition(3, 2, 0), RoadType.Cobblestone);
        foreach (var position in map.Positions(0))
        {
            var links = PathLinks.Roads(map, position);
            for (var i = 0; i < 8; i++)
            {
                if ((links & (1 << i)) == 0)
                {
                    continue;
                }

                var (dx, dy) = PathLinks.Directions[i];
                var back = PathLinks.Roads(map, new MapPosition(position.X + dx, position.Y + dy, 0));
                Assert.NotEqual(0, back & (1 << ((i + 4) % 8)));
            }
        }

        Assert.Equal(W | E, PathLinks.Roads(map, new MapPosition(3, 2, 0)) & (W | E));
    }
}
