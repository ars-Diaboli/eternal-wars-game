using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>What the fog shader's blurred mask can be near each tile (ADR-530): clear, hidden, veiled or mixed within three tiles.</summary>
public class FogReachTests
{
    private const int Size = 22; // a 20 × 20 map inside its border

    [Fact]
    public void AWhollyHiddenMask_IsHiddenOnEveryTile_TheBorderMixed()
    {
        var mask = Mask(255, 0);
        var reach = new FogReach(Size, Size);
        reach.UpdateAll(mask);

        Assert.All(Tiles(), t => Assert.Equal(FogReach.Hidden, At(reach, t.X, t.Y)));
        Assert.Equal(FogReach.Mixed, At(reach, 0, 5));
        Assert.Equal(FogReach.Mixed, At(reach, Size - 1, Size - 1));
    }

    [Fact]
    public void AHiddenTileOnClearGround_MixesEveryTileWithinThree_AndLeavesTheRestClear()
    {
        var mask = Mask(0, 0);
        Set(mask, 10, 10, 1, 0); // the faintest hint of fog, on the texel (11, 11)
        var reach = new FogReach(Size, Size);
        reach.UpdateAll(mask);

        foreach (var (x, y) in Tiles())
        {
            var near = Math.Max(Math.Abs(x - 11), Math.Abs(y - 11)) <= FogReach.Radius;
            Assert.Equal(near ? FogReach.Mixed : FogReach.Clear, At(reach, x, y));
        }
    }

    [Fact]
    public void GroundExploredAndOutOfSight_IsVeiled_AndATileInSightMixesItsNeighbours()
    {
        var mask = Mask(0, 255);
        Set(mask, 5, 15, 0, 0); // the texel (6, 16)
        var reach = new FogReach(Size, Size);
        reach.UpdateAll(mask);

        Assert.Equal(FogReach.Veiled, At(reach, 15, 5));
        Assert.Equal(FogReach.Mixed, At(reach, 9, 15));
        Assert.Equal(FogReach.Veiled, At(reach, 10, 16));
    }

    [Theory]
    [InlineData(0, FogReach.Clear)]
    [InlineData(255, FogReach.Veiled)]
    public void ContactAtAnExploredEdgeWaitsForItsSoilDonorAndResetsOnHandover(byte unseen, byte safe)
    {
        var mask = Mask(0, unseen);
        var reach = new FogReach(Size, Size);
        // The eastern neighbour contributes one quarter of the colour at x = 9.25.
        Set(mask, 10, 10, 255, 0);
        reach.UpdateAll(mask);
        Assert.Equal(FogReach.Mixed, At(reach, 10, 11));
        Set(mask, 10, 10, 0, unseen);
        reach.Update(mask, 11, 11, 11, 11);
        Assert.Equal(safe, At(reach, 10, 11));
        reach.UpdateAll(Mask(255, 0));
        Assert.Equal(FogReach.Hidden, At(reach, 10, 11));
    }

    [Fact]
    public void ARegionWorkedOutAgain_EndsAsTheWholeMaskWorkedOut()
    {
        var mask = Mask(255, 0);
        var reach = new FogReach(Size, Size);
        reach.UpdateAll(mask);
        for (var y = 6; y <= 9; y++)
        {
            for (var x = 4; x <= 12; x++)
            {
                Set(mask, x, y, (byte)((x * 37) % 256), (byte)(y % 2 * 255));
            }
        }

        reach.Update(mask, 5, 7, 13, 10); // texels: the tiles shifted by the border
        var whole = new FogReach(Size, Size);
        whole.UpdateAll(mask);

        Assert.Equal(whole.Rg, reach.Rg);
    }

    [Fact]
    public void ContactSurvivesMixedSightButWaitsForTheLastHiddenTileToClear()
    {
        var mask = Mask(0, 0);
        var reach = new FogReach(Size, Size);
        Set(mask, 10, 10, 0, 255);
        reach.UpdateAll(mask);
        Assert.Equal(FogReach.Mixed, At(reach, 11, 11));
        Assert.All(Tiles(), t => Assert.True(Explored(t.X, t.Y)));
        Assert.False(Explored(0, 1));

        Set(mask, 10, 10, 1, 193);
        reach.Update(mask, 11, 11, 11, 11);
        Assert.All(Tiles(), t => Assert.Equal(
            Math.Max(Math.Abs(t.X - 11), Math.Abs(t.Y - 11)) > 1, Explored(t.X, t.Y)));
        Assert.Equal(FogReach.Mixed, At(reach, 13, 11));
        Assert.True(Explored(13, 11));
        Set(mask, 10, 10, 0, 193);
        reach.Update(mask, 11, 11, 11, 11);
        Assert.All(Tiles(), t => Assert.True(Explored(t.X, t.Y)));

        bool Explored(int x, int y) => reach.Rg[(((y * Size) + x) * 2) + 1] == 255;
    }

    private static byte[] Mask(byte hidden, byte unseen)
    {
        var mask = new byte[Size * Size * 2];
        for (var i = 0; i < Size * Size; i++)
        {
            (mask[i * 2], mask[(i * 2) + 1]) = (hidden, unseen);
        }

        return mask;
    }

    /// <summary>The mask's texel of tile (<paramref name="x"/>, <paramref name="y"/>), past the border.</summary>
    private static void Set(byte[] mask, int x, int y, byte hidden, byte unseen)
    {
        var i = ((y + 1) * Size) + x + 1;
        (mask[i * 2], mask[(i * 2) + 1]) = (hidden, unseen);
    }

    private static byte At(FogReach reach, int x, int y) => reach.Rg[((y * Size) + x) * 2];

    /// <summary>The map's tiles as texels of the reach (inside the border).</summary>
    private static IEnumerable<(int X, int Y)> Tiles() =>
        from y in Enumerable.Range(1, Size - 2) from x in Enumerable.Range(1, Size - 2) select (x, y);
}
