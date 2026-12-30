using System.Numerics;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class TownShadowFacesTests
{
    // One clockwise roof triangle, and a small clockwise detail in its projection.
    private static Vector3[] Roof(float z) =>
    [
        new(0, 0, 10), new(0, 10, 10), new(10, 0, 10),
        new(1, 1, z), new(1, 2, z), new(2, 1, z),
    ];

    [Fact]
    public void FullyCoveredFacesAreRemovedEvenWhenListedBeforeTheRoof()
    {
        int[] indices = [3, 4, 5, 0, 1, 2];
        int kept = TownShadowFaces.Compact(Roof(5), indices);
        Assert.Equal([0, 1, 2], indices[..kept]);
    }

    [Fact]
    public void ReversedRoofCannotHideTheDetail()
    {
        int[] indices = [0, 2, 1, 3, 4, 5];
        int kept = TownShadowFaces.Compact(Roof(5), indices);
        Assert.Equal([3, 4, 5], indices[..kept]);
    }

    [Fact]
    public void ProjectingPastTheEavesKeepsTheEntireFace()
    {
        var points = Roof(1);
        points[5].X = 9.01f;
        int[] indices = [0, 1, 2, 3, 4, 5];
        Assert.Equal(6, TownShadowFaces.Compact(points, indices));
    }

    [Theory]
    [InlineData(9.98f)]
    [InlineData(11)]
    public void CoplanarTrimAndChimneysAreKept(float z)
    {
        int[] indices = [0, 1, 2, 3, 4, 5];
        Assert.Equal(6, TownShadowFaces.Compact(Roof(z), indices));
    }

    [Fact]
    public void DepthVariesAlongAnInclinedRoof()
    {
        var points = Roof(6);
        points[1].Z = 0;
        points[2].Z = 0;
        int[] indices = [0, 1, 2, 3, 4, 5];
        // z = 10 - x - y on the roof. Keep the detail if it touches a cell at the same depth.
        Assert.Equal(6, TownShadowFaces.Compact(points, indices));
        points[3].Z = points[4].Z = points[5].Z = 5;
        Assert.Equal(3, TownShadowFaces.Compact(points, indices));
    }
}
