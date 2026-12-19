using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The smooth ground the 3D view shows (ADR-209): through the shown corners (ADR-478), inside each tile's corners, flat where they are, smooth;
/// rock lifted above it.
/// </summary>
public class ReliefSurfaceTests
{
    [Fact]
    public void RollingGround_IsBoundedAndContinuousAcrossPartialMeshUpdates()
    {
        var map = new AdventureMap(8, 8);
        for (var y = 0; y <= 8; y++)
        {
            for (var x = 0; x <= 8; x++)
            {
                map.SetCorner(0, x, y, 8);
            }
        }

        var grid = LandscapeSurface.Grid(map, 0, -0.5f, -0.5f, 0.25f, 33, 33);
        var part = LandscapeSurface.Grid(map, 0, -0.5f, -0.5f, 0.25f, 5, 6, 12, 15);
        for (var i = 0; i < 12; i++)
        {
            for (var j = 0; j < 15; j++)
            {
                var x = ((i + 5) * 0.25f) - 0.5f;
                var y = ((j + 6) * 0.25f) - 0.5f;
                Assert.Equal(grid[i + 5, j + 6], part[i, j]);
                Assert.Equal(LandscapeSurface.HeightAt(map, 0, x, y), part[i, j], 5);
                Assert.InRange(Math.Abs(part[i, j] - ReliefSurface.HeightAt(map, 0, x, y)), 0f, LandscapeSurface.Amplitude);
            }
        }

        Assert.NotEqual(grid[6, 8], grid[9, 8]);
        Assert.Equal(LandscapeSurface.HeightAt(map, 0, -0.5f, 1), LandscapeSurface.HeightAt(map, 0, -3, 1));
    }

    [Fact]
    public void RollingGround_BlendsThePaintedLevelBetweenTileCentres()
    {
        var map = new AdventureMap(6, 6, levels: 2);
        for (var level = 0; level < 2; level++)
        {
            for (var y = 0; y <= 6; y++)
            {
                for (var x = 0; x <= 6; x++)
                {
                    map.SetCorner(level, x, y, 12);
                }
            }
        }

        float At(float x, float y) => LandscapeSurface.HeightAt(map, 1, x, y);
        var grass = At(2.5f, 3);
        var neighbour = At(3, 3);
        map.SetTerrain(new(2, 3, 1), TerrainType.Sand);
        var blend = At(2.5f, 3);
        Assert.Equal(neighbour, At(3, 3));
        map.SetTerrain(new(3, 3, 1), TerrainType.Sand);
        var sand = At(2.5f, 3);
        Assert.NotEqual(grass, sand);
        Assert.Equal((grass + sand) / 2, blend, 5);
        Assert.Equal(grass, LandscapeSurface.HeightAt(map, 0, 2.5f, 3));

        map.SetTerrain(new(3, 4, 1), TerrainType.Snow);
        var part = LandscapeSurface.Grid(map, 1, -0.5f, -0.5f, 0.25f, 9, 12, 9, 9);
        for (var i = 0; i < 9; i++)
        {
            for (var j = 0; j < 9; j++)
            {
                Assert.Equal(At(1.75f + (0.25f * i), 2.5f + (0.25f * j)), part[i, j], 5);
            }
        }
    }

    [Theory]
    [InlineData(TerrainType.Grass, 0.30f)]
    [InlineData(TerrainType.Sand, 0.50f)]
    [InlineData(TerrainType.Snow, 0.70f)]
    [InlineData(TerrainType.Ice, 0.40f)]
    [InlineData(TerrainType.Lava, 0.40f)]
    [InlineData(TerrainType.Subterranean, 0.40f)]
    [InlineData(TerrainType.Rough, 0.40f)]
    [InlineData(TerrainType.Wasteland, 0.40f)]
    public void RollingGround_StaysInTheTerrainEnvelope(TerrainType terrain, float strength)
    {
        var map = new AdventureMap(24, 24, fill: terrain);
        for (var y = 0; y <= 24; y++)
        {
            for (var x = 0; x <= 24; x++)
            {
                map.SetCorner(0, x, y, 16);
            }
        }

        var relief = ReliefSurface.Grid(map, 0, 0, 0, 0.25f, 96, 96);
        var grid = LandscapeSurface.Grid(map, 0, 0, 0, 0.25f, 96, 96);
        var peak = 0f;
        for (var i = 0; i < 96; i++)
        {
            for (var j = 0; j < 96; j++)
            {
                peak = Math.Max(peak, Math.Abs(grid[i, j] - relief[i, j]));
            }
        }

        var envelope = 0.14f + (0.46f * strength);
        Assert.InRange(peak, envelope * 0.85f, Math.Min(envelope, LandscapeSurface.Amplitude));
    }

    [Fact]
    public void RollingGround_LeavesWaterAndLowBanksAlone()
    {
        var map = new AdventureMap(8, 8);
        for (var y = 0; y <= 8; y++)
        {
            for (var x = 0; x <= 8; x++)
            {
                map.SetCorner(0, x, y, x - 6);
            }
        }

        for (var x = 0; x < 8; x++)
        {
            Assert.Equal(ReliefSurface.HeightAt(map, 0, x, 3), LandscapeSurface.HeightAt(map, 0, x, 3));
        }
    }

    private static AdventureMap RandomMap(int seed, int size = 8)
    {
        var random = new GameRandom((ulong)seed);
        var map = new AdventureMap(size, size);
        for (var cy = 0; cy <= size; cy++)
        {
            for (var cx = 0; cx <= size; cx++)
            {
                map.SetCorner(0, cx, cy, random.NextInclusive(-24, 40));
            }
        }

        return map;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheSurface_PassesThroughEveryCorner(int seed)
    {
        var map = RandomMap(seed);

        for (var cy = 0; cy <= map.Height; cy++)
        {
            for (var cx = 0; cx <= map.Width; cx++)
            {
                Assert.Equal(ShownRelief.At(map, 0, cx, cy) / ReliefLimits.StepsPerCell, ReliefSurface.HeightAt(map, 0, cx - 0.5f, cy - 0.5f), 4);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OverATile_TheSurfaceStaysBetweenItsCorners(int seed)
    {
        var map = RandomMap(seed);

        foreach (var tile in map.Positions(0))
        {
            var corners = new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select(c => ShownRelief.At(map, 0, tile.X + c.Item1, tile.Y + c.Item2) / ReliefLimits.StepsPerCell).ToList();
            for (var i = 0; i <= 10; i++)
            {
                for (var j = 0; j <= 10; j++)
                {
                    var height = ReliefSurface.HeightAt(map, 0, tile.X - 0.5f + (i / 10f), tile.Y - 0.5f + (j / 10f));
                    Assert.InRange(height, corners.Min() - 1e-5f, corners.Max() + 1e-5f);
                }
            }
        }
    }

    [Fact]
    public void FlatGround_StaysFlatUpToACliff()
    {
        // A plateau at 32 beside a plain at 0: no ripple on either side of the step.
        var map = new AdventureMap(8, 3);
        for (var cy = 0; cy <= 3; cy++)
        {
            for (var cx = 5; cx <= 8; cx++)
            {
                map.SetCorner(0, cx, cy, 32);
            }
        }

        for (var x = -0.5f; x <= 7.5f; x += 0.125f)
        {
            var height = ReliefSurface.HeightAt(map, 0, x, 1);
            var expected = x <= 3.5f ? 0f : x >= 4.5f ? 4f : (float?)null;
            if (expected is { } flat)
            {
                Assert.Equal(flat, height);
            }
            else
            {
                Assert.InRange(height, 0f, 4f);
            }
        }
    }

    [Fact]
    public void TheSurface_IsSmoothAcrossTileEdges()
    {
        // A steady rise from both sides: the slope just left of a corner is the slope just right of it (bilinear sampling kinks there).
        var map = new AdventureMap(6, 1);
        foreach (var (cx, height) in new[] { (0, 0), (1, 4), (2, 12), (3, 16), (4, 24), (5, 26), (6, 40) })
        {
            map.SetCorner(0, cx, 0, height);
            map.SetCorner(0, cx, 1, height);
        }

        const float e = 1e-2f;
        for (var cx = 1; cx <= 5; cx++)
        {
            var at = cx - 0.5f;
            var left = (ReliefSurface.HeightAt(map, 0, at, 0) - ReliefSurface.HeightAt(map, 0, at - e, 0)) / e;
            var right = (ReliefSurface.HeightAt(map, 0, at + e, 0) - ReliefSurface.HeightAt(map, 0, at, 0)) / e;
            Assert.InRange(Math.Abs(left - right), 0f, 0.1f);
        }
    }

    [Fact]
    public void PastTheEdge_TheNearestEdgeHolds()
    {
        var map = RandomMap(4, size: 3);

        Assert.Equal(ReliefSurface.HeightAt(map, 0, -0.5f, 1.2f), ReliefSurface.HeightAt(map, 0, -3f, 1.2f));
        Assert.Equal(ReliefSurface.HeightAt(map, 0, 1.7f, 2.5f), ReliefSurface.HeightAt(map, 0, 1.7f, 9f));
    }

    [Fact]
    public void AChange_MovesTheShownGroundOnlyOverTilesTouchingItsReach()
    {
        var map = RandomMap(5, size: 14);
        var before = map.Positions(0).ToDictionary(t => t, t => Samples(map, t));

        map.SetCorner(0, 7, 7, map.GetCorner(0, 7, 7) + 20);
        var reach = ReliefSurface.Reach(new CornerArea(7, 7, 7, 7));

        // The shown corners round it may even out with it (ADR-478), and the surface's tangents reach one corner further.
        foreach (var tile in map.Positions(0))
        {
            var moved = !before[tile].SequenceEqual(Samples(map, tile));
            Assert.True(!moved || reach.Touches(tile), $"{tile} moved outside the reach");
            Assert.Equal(tile.X is >= 3 and <= 10 && tile.Y is >= 3 and <= 10, reach.Touches(tile));
        }

        // The tiles the corner is on move, and so (here) do some beside them.
        Assert.All(map.Positions(0).Where(t => t.X is 6 or 7 && t.Y is 6 or 7), t => Assert.NotEqual(before[t], Samples(map, t)));
        Assert.Contains(map.Positions(0), t => !(t.X is 6 or 7 && t.Y is 6 or 7) && !before[t].SequenceEqual(Samples(map, t)));
    }

    [Theory]
    [InlineData(-2.75f, -1.5f, 0.25f, 30, 26)] // over the edges and past them
    [InlineData(1.5f, 2.25f, 0.125f, 9, 13)] // inside
    [InlineData(-0.5f, -0.5f, 1f, 9, 9)] // on the corners
    public void TheGrid_IsTheSurfaceAtEachPoint(float left, float top, float step, int columns, int rows)
    {
        var map = RandomMap(6);

        var grid = ReliefSurface.Grid(map, 0, left, top, step, columns, rows);

        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < columns; i++)
            {
                Assert.Equal(ReliefSurface.HeightAt(map, 0, left + (i * step), top + (j * step)), grid[i, j], 5);
            }
        }
    }

    [Fact]
    public void APartOfTheGrid_IsTheWholeGridThere_BitForBit()
    {
        // A generated map has rock, water, beaches and cliffs: parts with and without rock near them (ADR-533).
        var map = MapGenerator.Generate(BuiltInTemplates.Find("duel")!, 48, seed: 5).Map;
        const float step = 1f / 6;
        var (left, top, columns, rows) = (-0.5f - step, -0.5f - step, (48 * 6) + 3, (48 * 6) + 3);
        for (var level = 0; level < map.Levels; level++)
        {
            var whole = ReliefSurface.Grid(map, level, left, top, step, columns, rows);
            var random = new Random(level);
            for (var part = 0; part < 40; part++)
            {
                var (firstColumn, firstRow) = (random.Next(columns), random.Next(rows));
                var (width, height) = (random.Next(1, Math.Min(40, columns - firstColumn) + 1), random.Next(1, Math.Min(40, rows - firstRow) + 1));
                var grid = ReliefSurface.Grid(map, level, left, top, step, firstColumn, firstRow, width, height);
                for (var j = 0; j < height; j++)
                {
                    for (var i = 0; i < width; i++)
                    {
                        Assert.Equal(BitConverter.SingleToInt32Bits(whole[firstColumn + i, firstRow + j]), BitConverter.SingleToInt32Bits(grid[i, j]));
                        var (x, y) = (left + ((firstColumn + i) * step), top + ((firstRow + j) * step));
                        Assert.Equal(ReliefSurface.HeightAt(map, level, x, y), grid[i, j], 4); // rock lifted where it stands, as a point alone is
                    }
                }
            }
        }
    }

    [Fact]
    public void Rock_StandsAboveTheSurface_OffItNothingDoes()
    {
        var map = new AdventureMap(9, 5);
        for (var y = 0; y < 5; y++)
        {
            for (var x = 4; x < 9; x++)
            {
                map.SetTerrain(new MapPosition(x, y), TerrainType.Rock);
            }
        }

        Assert.Equal(0f, ReliefSurface.Lift(map, 0, 2f, 2f));
        Assert.Equal(0f, ReliefSurface.Lift(map, 0, 3.5f, 2f)); // the edge rock shares with the grass
        Assert.InRange(ReliefSurface.Lift(map, 0, 6f, 2f), ReliefSurface.RockLift * 0.6f, ReliefSurface.MostLift);
        Assert.InRange(ReliefSurface.Lift(map, 0, 3.6f, 2f), 0f, ReliefSurface.Lift(map, 0, 6f, 2f)); // rising from it
    }

    [Fact]
    public void ARockWallOneTileWide_StandsUpAlongItsMiddle()
    {
        var map = new AdventureMap(7, 5);
        for (var y = 0; y < 5; y++)
        {
            map.SetTerrain(new MapPosition(3, y), TerrainType.Rock);
        }

        Assert.True(ReliefSurface.Lift(map, 0, 3f, 2f) > 0);
        Assert.Equal(0f, ReliefSurface.Lift(map, 0, 2.5f, 2f));
        Assert.Equal(0f, ReliefSurface.Lift(map, 0, 1f, 2f));
    }

    private static float[] Samples(AdventureMap map, MapPosition tile) =>
        [.. from i in Enumerable.Range(0, 9) from j in Enumerable.Range(0, 9) select ReliefSurface.HeightAt(map, 0, tile.X - 0.5f + (i / 8f), tile.Y - 0.5f + (j / 8f))];
}
