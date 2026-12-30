using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The corner heights the 3D view draws (ADR-478, ADR-483): gentle steps evened out, larger ones kept, the shoreline rounded, a diagonal coast's
/// waterline and cliff straight.
/// </summary>
public class ShownReliefTests
{
    [Fact]
    public void AGentleSlope_StoredInTerraces_IsShownEven()
    {
        // 8, 8, 9, 9, 10, 10, …: the stored steps of a slope of half an eighth a corner.
        var map = new AdventureMap(12, 4);
        for (var cy = 0; cy <= 4; cy++)
        {
            for (var cx = 0; cx <= 12; cx++)
            {
                map.SetCorner(0, cx, cy, 8 + (cx / 2));
            }
        }

        var shown = Enumerable.Range(0, 13).Select(cx => ShownRelief.At(map, 0, cx, 2)).ToList();

        // Inside (away from the map's edges) each corner rises by half an eighth: no flats and steps.
        for (var cx = 3; cx <= 10; cx++)
        {
            Assert.Equal(0.5f, shown[cx] - shown[cx - 1], 3);
        }
    }

    [Fact]
    public void AStepLargerThanTheThreshold_IsKept()
    {
        var map = new AdventureMap(8, 3);
        for (var cy = 0; cy <= 3; cy++)
        {
            for (var cx = 4; cx <= 8; cx++)
            {
                map.SetCorner(0, cx, cy, ShownRelief.Threshold + 1);
            }
        }

        for (var cx = 0; cx <= 8; cx++)
        {
            Assert.Equal(map.GetCorner(0, cx, 1), ShownRelief.At(map, 0, cx, 1));
        }
    }

    [Fact]
    public void Rock_ScalesOnlyItsShownRise_AndTheBedStaysUnderTheSurface()
    {
        var map = new AdventureMap(9, 3);
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                map.SetTerrain(new MapPosition(x, y), TerrainType.Water);
                map.SetTerrain(new MapPosition(x + 6, y), TerrainType.Rock);
            }
        }

        ReliefShaper.FromTerrain(map);

        var stored = map.Corners(0).ToArray();
        var foot = map.GetCorner(0, 6, 1);
        Assert.Equal(foot, ShownRelief.At(map, 0, 6, 1));
        foreach (var cx in new[] { 7, 8 })
        {
            Assert.Equal(foot + (0.75f * (map.GetCorner(0, cx, 1) - foot)), ShownRelief.At(map, 0, cx, 1));
        }
        Assert.Equal(stored, map.Corners(0).ToArray());

        foreach (var cx in new[] { 0, 1, 2 })
        {
            Assert.True(ShownRelief.At(map, 0, cx, 1) < ReliefLimits.SeaLevel);
        }
    }

    [Fact]
    public void ThinWall_ReducesItsLiftOnBothTheMeshAndThePickingSurface()
    {
        var map = new AdventureMap(7, 5);
        for (var y = 0; y < map.Height; y++)
        {
            map.SetTerrain(new MapPosition(3, y), TerrainType.Rock);
        }

        ReliefShaper.FromTerrain(map);
        Assert.Equal(1.125f, ReliefSurface.RockLift);
        var lift = ReliefSurface.Lift(map, 0, 3f, 2f);
        Assert.InRange(lift, 1.125f * 0.65f, 1.125f * 1.35f);
        var wall = ReliefSurface.Grid(map, 0, 2.5f, 2f, 0.5f, 3, 1);
        Assert.Equal(1f, wall[0, 0]);
        Assert.Equal(1f + lift, wall[1, 0]);
        Assert.Equal(1f, wall[2, 0]);
        Assert.Equal(wall[1, 0], ReliefSurface.HeightAt(map, 0, 3f, 2f));
    }

    [Fact]
    public void RaisingTheFoot_MovesTheShownRock_WithoutReshapingTheRidge()
    {
        var map = new AdventureMap(24, 18);
        for (var y = 0; y < map.Height; y++)
        {
            for (var x = 10; x < map.Width; x++)
            {
                map.SetTerrain(new MapPosition(x, y), TerrainType.Rock);
            }
        }

        ReliefShaper.FromTerrain(map);
        map.SetCorner(0, 12, 9, 48);
        Assert.Equal(38f, ShownRelief.At(map, 0, 12, 9)); // 8 + 0.75 × (48 − 8)
        for (var y = 7; y <= 11; y++)
        {
            map.SetCorner(0, 10, y, 24);
        }

        Assert.Equal(24f, ShownRelief.At(map, 0, 10, 9));
        Assert.Equal(42f, ShownRelief.At(map, 0, 12, 9)); // 24 + 0.75 × (48 − 24)
        Assert.Equal(48, map.GetCorner(0, 12, 9));
        AssertSameAsWhole(map, 0);
    }

    [Fact]
    public void DeepRock_UsesTheShapersFallbackAndStaysInsideThePickingBounds()
    {
        var map = new AdventureMap(9, 9, fill: TerrainType.Rock);
        ReliefShaper.FromTerrain(map);
        var peak = map.GetCorner(0, 4, 4);
        var shown = ShownRelief.At(map, 0, 4, 4);
        Assert.Equal(8f + (0.75f * (peak - 8f)), shown);
        Assert.InRange(shown, ShownRelief.MinimumWithRock(peak), peak);
        Assert.Equal(8f, ShownRelief.MinimumWithRock(8));
    }

    [Theory]
    [InlineData(1)] // a diagonal coast
    [InlineData(2)] // one twice as steep
    public void ADiagonalBeach_HasAStraightWaterline(int slope)
    {
        var map = Coast(slope, cliffs: false);

        var line = Crossings(map, slope, 0f);
        Assert.InRange(line.Max() - line.Min(), 0f, 0.1f); // along the coast's line, not its tiles' steps
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ADiagonalCliffCoast_HasAStraightEdge_AndDropsSteeply(int slope)
    {
        var map = Coast(slope, cliffs: true);

        // Where the face passes half its height: straight along the coast.
        var line = Crossings(map, slope, ReliefTable.Of(TerrainType.Grass).Base / 2f / ReliefLimits.StepsPerCell);
        Assert.InRange(line.Max() - line.Min(), 0f, 0.1f);

        // The ground stays level up to the edge, and the bed lies deep half a tile past it.
        var y = 10;
        var edge = (20 - (y / (float)slope)) - 0.5f;
        Assert.True(ReliefSurface.HeightAt(map, 0, edge - 0.6f, y) > 0.9f);
        Assert.True(ReliefSurface.HeightAt(map, 0, edge + 0.6f, y) < -0.5f);
    }

    /// <summary>A grass map with deep water where x + y / <paramref name="slope"/> ≥ 20, its shores beaches or cliffs.</summary>
    private static AdventureMap Coast(int slope, bool cliffs)
    {
        var map = new AdventureMap(28, 24);
        for (var y = 0; y < 24; y++)
        {
            for (var x = 0; x < 28; x++)
            {
                map.SetTerrain(new MapPosition(x, y), (x * slope) + y >= 20 * slope ? TerrainType.Water : TerrainType.Grass);
            }
        }

        ReliefShaper.FromTerrain(map, cliffs ? _ => true : null);
        return map;
    }

    /// <summary>
    /// For each row where the coast lies away from the map's edges, where the shown ground first falls under <paramref name="height"/> going east, less the coast's
    /// own line (x + y / slope = 20 on the tiles' edges): a straight edge gives the same number on every row.
    /// </summary>
    private static List<float> Crossings(AdventureMap map, int slope, float height)
    {
        var line = new List<float>();
        for (var y = 4f; y <= Math.Min(19f, 15f * slope); y += 0.25f) // the coast four tiles or more from the map's edges
        {
            var x = 0f;
            while (ReliefSurface.HeightAt(map, 0, x, y) >= height)
            {
                x += 0.01f;
            }

            line.Add(x + (y / slope));
        }

        return line;
    }

    [Fact]
    public void TheShoreline_BulgesIntoTheWaterAtAPointOfLand_AndIntoTheLandAtABay()
    {
        // A bay of water poking into the land from the left, and land poking into the water on the right.
        var map = Sketch(
            "........~~~~~~~~",
            "~~~.....~~~~~~~~",
            "........~~~.....",
            "........~~~~~~~~",
            "........~~~~~~~~");
        ReliefShaper.FromTerrain(map);

        Assert.Equal(ReliefLimits.SeaLevel, map.GetCorner(0, 3, 2)); // stored on the sea level, both
        Assert.Equal(ReliefLimits.SeaLevel, map.GetCorner(0, 11, 3));
        Assert.True(ShownRelief.At(map, 0, 3, 2) > 0); // the bay's tip: little water round it, the waterline curves inside it
        Assert.True(ShownRelief.At(map, 0, 11, 3) < 0); // the point's tip: much water round it, the land rounds off under the surface
    }

    [Fact]
    public void AChange_IsShownAtOnce()
    {
        var map = new AdventureMap(4, 4);
        Assert.Equal(0f, ShownRelief.At(map, 0, 2, 2));

        map.SetCorner(0, 2, 2, 24);

        Assert.Equal(24f, ShownRelief.At(map, 0, 2, 2));
    }

    /// <summary>
    /// What a change works out again (ADR-533) is exactly what working out the whole level gives: random strokes of terrain (water, shallows,
    /// rock, beach, dry ground) and of heights (round the sea level too, so cliff coasts come and go) on a generated map of two levels, each
    /// level's shown corners and coast compared bit for bit, after every stroke, with a copy of the map worked out from nothing.
    /// </summary>
    [Fact]
    public void RandomStrokes_AreShownExactlyAsTheWholeLevelWorkedOutAgain()
    {
        var map = MapGenerator.Generate(BuiltInTemplates.Find("duel")!, 48, seed: 5).Map;
        var random = new Random(7);
        TerrainType[] paints = [TerrainType.Water, TerrainType.ShallowWater, TerrainType.Rock, TerrainType.Beach, TerrainType.Grass, TerrainType.Sand];
        for (var level = 0; level < map.Levels; level++)
        {
            AssertSameAsWhole(map, level); // worked out whole first: every stroke after it is worked out in part
        }

        for (var stroke = 0; stroke < 120; stroke++)
        {
            var level = random.Next(map.Levels);
            var (x, y, radius) = (random.Next(map.Width), random.Next(map.Height), random.Next(4));
            var terrain = paints[random.Next(paints.Length)];
            var heights = random.Next(3); // 0 terrain, 1 heights, 2 both
            for (var dy = -radius; dy <= radius; dy++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var tile = new MapPosition(x + dx, y + dy, level);
                    if (heights != 1 && map.Contains(tile))
                    {
                        map.SetTerrain(tile, terrain);
                    }

                    if (heights != 0 && map.ContainsCorner(level, tile.X, tile.Y))
                    {
                        map.SetCorner(level, tile.X, tile.Y, ReliefLimits.SeaLevel + random.Next(-6, 12));
                    }
                }
            }

            AssertSameAsWhole(map, level);
            AssertSameAsWhole(map, (level + 1) % map.Levels); // the other level, unchanged at a later revision
        }
    }

    [Fact]
    public void TheLastCliffGoing_AndANewOne_AreShownAsTheWholeLevelWorkedOutAgain()
    {
        var map = Sketch("....~~~~", "....~~~~", "....~~~~", "....~~~~");
        ReliefShaper.FromTerrain(map);
        map.SetCorner(0, 4, 2, ReliefLimits.SeaLevel + 8); // a lip: a cliff coast
        Assert.NotNull(ShownRelief.Coast(map, 0));
        AssertSameAsWhole(map, 0);

        map.SetCorner(0, 4, 2, ReliefLimits.SeaLevel); // a beach again: no cliff left
        AssertSameAsWhole(map, 0);
        Assert.Null(ShownRelief.Coast(map, 0));

        map.SetCorner(0, 4, 1, ReliefLimits.SeaLevel + 8);
        AssertSameAsWhole(map, 0);
        Assert.NotNull(ShownRelief.Coast(map, 0));
    }

    /// <summary>The level's shown corners and coast as kept with <paramref name="map"/> are, bit for bit, those of a fresh copy of it.</summary>
    private static void AssertSameAsWhole(AdventureMap map, int level)
    {
        var fresh = map.Reframed(map.Width, map.Height, 0, 0);
        Assert.Equal(Bits(ShownRelief.Corners(fresh, level)), Bits(ShownRelief.Corners(map, level)));
        var (expected, actual) = (ShownRelief.Coast(fresh, level), ShownRelief.Coast(map, level));
        Assert.Equal(expected is null, actual is null);
        if (expected is not null && actual is not null)
        {
            Assert.Equal(Bits(expected.Upper), Bits(actual.Upper));
            Assert.Equal(Bits(expected.Lower), Bits(actual.Lower));
            Assert.Equal(Bits(expected.Share), Bits(actual.Share));
            Assert.Equal(expected.Tiles, actual.Tiles);
        }

        static int[] Bits(float[] values) => [.. values.Select(BitConverter.SingleToInt32Bits)];
    }

    private static AdventureMap Sketch(params string[] rows)
    {
        var map = new AdventureMap(rows[0].Length, rows.Length);
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                map.SetTerrain(new MapPosition(x, y), rows[y][x] == '~' ? TerrainType.Water : TerrainType.Grass);
            }
        }

        return map;
    }
}
