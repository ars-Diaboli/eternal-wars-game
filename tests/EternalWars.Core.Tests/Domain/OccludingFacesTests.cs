using System.Numerics;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class OccludingFacesTests
{
    private static readonly Vector3[] Points = [Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.One, new(0, 0, 0.00001f)];

    [Fact]
    public void EveryLevelMustContainTheExactFaceRegardlessOfRotationOrWinding()
    {
        var actual = OccludingFaces.Shared(Points, [0, 1, 2, 0, 2, 3, 0, 1, 3],
            [[2, 1, 0, 2, 3, 0], [1, 2, 0, 3, 1, 0]]);
        Assert.Equal([0, 1, 2], actual);
    }

    [Fact]
    public void MissingFaceCannotCloseAnOpeningAtAnotherDetailLevel()
    {
        Assert.Empty(OccludingFaces.Shared(Points, [0, 1, 2, 0, 2, 3], [[0, 1, 3, 1, 2, 3]]));
        Assert.Empty(OccludingFaces.Shared(Points, [0, 1, 2], [[]]));
    }

    [Fact]
    public void StaticMeshKeepsOnlySubstantialFacesAndDropsDuplicates()
    {
        var actual = OccludingFaces.Shared(Points, [1, 2, 0, 0, 2, 1, 1, 0, 4, 2, 2, 2], []);
        Assert.Equal([0, 1, 2], actual);
    }
}
