using System.Numerics;
using EternalWars.Core.Domain.Map;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The roads' smooth centre lines (ADR-482): round bends, a slight twist on straight stretches, unbroken chains.</summary>
public class PathCurvesTests
{
    /// <summary>The curves of a level whose <c>#</c> tiles have a road.</summary>
    private static PathCurves.Layout Of(params string[] rows) =>
        PathCurves.Of((x, y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] == '#', rows[0].Length, rows.Length);

    /// <summary>The pieces in chain order: each one's first point where another ends, starting from a piece nothing ends at.</summary>
    private static List<PathCurves.Piece> Chain(PathCurves.Layout layout)
    {
        var pieces = layout.Pieces.ToList();
        var chain = new List<PathCurves.Piece> { pieces.Single(p => !pieces.Any(q => q != p && Vector2.Distance(q.Points[^1], p.Points[0]) < 1e-4f)) };
        while (pieces.FirstOrDefault(p => !chain.Contains(p) && Vector2.Distance(chain[^1].Points[^1], p.Points[0]) < 1e-4f) is { } next)
        {
            chain.Add(next);
        }

        return chain;
    }

    private static float Turn(Vector2 a, Vector2 b) => MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(a), Vector2.Normalize(b)), -1, 1));

    [Fact]
    public void RiverMeandersMoreThanARoadAndStaysInsideItsTiles()
    {
        var river = PathCurves.Of((x, y) => y == 1 && x is >= 0 and < 24, 24, 3, river: true);
        var points = Chain(river).SelectMany(p => p.Points).ToArray();
        Assert.All(points, p => Assert.InRange(p.Y, 0.5f, 1.5f));
        Assert.Contains(points, p => p.Y > 1 + PathCurves.Twist * 2);
        Assert.Contains(points, p => p.Y < 1 - PathCurves.Twist * 2);
        Assert.Equal(new Vector2(0, 1), points[0]);
        Assert.Equal(new Vector2(23, 1), points[^1]);
    }

    [Fact]
    public void RiverStaircaseHasContinuousBanksAndFlowThroughTheBends()
    {
        string[] rows = ["###....", "..###..", "....###"];
        var river = PathCurves.Of((x, y) => x is >= 0 and < 7 && y is >= 0 and < 3 && rows[y][x] == '#', 7, 3, river: true);
        Assert.Equal(2, river.Nodes.Count);
        var pieces = Chain(river);
        Assert.Equal(16, pieces.Count);
        foreach (var (a, b) in pieces.Zip(pieces.Skip(1)))
        {
            Assert.True(Vector2.Distance(a.Points[^1], b.Points[0]) < 0.0001f);
            Assert.True(Vector2.Distance(a.Tangents[^1], b.Tangents[0]) < 0.0001f);
            Assert.Equal(a.StartLength + a.Points.Zip(a.Points.Skip(1), Vector2.Distance).Sum(), b.StartLength, 3);
        }
    }

    [Fact]
    public void AStraightRoad_EndsOnItsEndTiles_AndTwistsALittleBetween()
    {
        var layout = Of(".........", ".#######.", ".........");
        var chain = Chain(layout);
        Assert.Equal(12, chain.Count); // six links, each cut in two
        Assert.Equal([(1, 1), (7, 1)], layout.Nodes.OrderBy(n => n.X).ToList());
        var ends = new[] { chain[0].Points[0], chain[^1].Points[^1] }.OrderBy(p => p.X).ToList();
        Assert.Equal(new Vector2(1, 1), ends[0]);
        Assert.Equal(new Vector2(7, 1), ends[1]);
        var points = chain.SelectMany(p => p.Points).ToList();
        Assert.All(points, p => Assert.InRange(p.Y, 1 - PathCurves.Twist, 1 + PathCurves.Twist));
        Assert.Contains(points, p => MathF.Abs(p.Y - 1) > 0.005f); // not ruler-straight
    }

    [Fact]
    public void ABend_TurnsInACurve_InsideItsCornerTile()
    {
        var chain = Chain(Of(".....", ".###.", "...#.", "...#.", "....."));
        var points = chain.SelectMany(p => p.Points).ToList();

        // No sharp corner: each step turns a little, never the bend's whole quarter at once.
        for (var i = 2; i < points.Count; i++)
        {
            var (a, b) = (points[i - 1] - points[i - 2], points[i] - points[i - 1]);
            if (a.Length() > 1e-5f && b.Length() > 1e-5f)
            {
                Assert.True(Turn(a, b) < 0.35f, $"a step turns {Turn(a, b)} at {points[i - 1]}");
            }
        }

        // The curve cuts the corner: it passes inside the corner tile, short of its centre.
        var nearest = points.Min(p => Vector2.Distance(p, new Vector2(3, 1)));
        Assert.InRange(nearest, 0.1f, 0.5f);
    }

    [Fact]
    public void AChain_RunsOnUnbroken_PointsTangentsAndLength()
    {
        var chain = Chain(Of("......", ".####.", "....#.", "..###.", "......"));
        for (var i = 1; i < chain.Count; i++)
        {
            var (before, after) = (chain[i - 1], chain[i]);
            Assert.True(Vector2.Distance(before.Points[^1], after.Points[0]) < 1e-4f);
            Assert.True(Vector2.Distance(before.Tangents[^1], after.Tangents[0]) < 1e-3f);
            var length = before.StartLength + before.Points.Zip(before.Points.Skip(1), Vector2.Distance).Sum();
            Assert.Equal(length, after.StartLength, 3);
        }

        Assert.All(chain.SelectMany(p => p.Tangents), t => Assert.Equal(1f, t.Length(), 3));
    }

    [Fact]
    public void AFork_IsANode_EachBranchEndingOnItsCentre()
    {
        var layout = Of(".....", "#####", "..#..", "..#..");
        Assert.Contains((2, 1), layout.Nodes);
        var atFork = layout.Pieces.Where(p => p.X == 2 && p.Y == 1).ToList();
        Assert.Equal(3, atFork.Count);
        Assert.All(atFork, p => Assert.True(
            Vector2.Distance(p.Points[0], new Vector2(2, 1)) < 1e-4f || Vector2.Distance(p.Points[^1], new Vector2(2, 1)) < 1e-4f));
    }

    [Fact]
    public void ALoneTile_IsANodeWithoutCurves_AndALoop_HasNoNode()
    {
        var lone = Of("...", ".#.", "...");
        Assert.Empty(lone.Pieces);
        Assert.Equal([(1, 1)], lone.Nodes);

        var loop = Of(".....", ".###.", ".#.#.", ".###.", ".....");
        Assert.Empty(loop.Nodes);
        Assert.Equal(16, loop.Pieces.Count); // eight links round the ring
    }

    [Fact]
    public void TheSameRoads_GiveTheSameCurves_AndAnotherSaltAnotherTwist()
    {
        string[] rows = [".........", ".#######.", "........."];
        bool Has(int x, int y) => y is >= 0 and < 3 && x is >= 0 and < 9 && rows[y][x] == '#';
        var (a, b, c) = (PathCurves.Of(Has, 9, 3), PathCurves.Of(Has, 9, 3), PathCurves.Of(Has, 9, 3, salt: 1));
        Assert.Equal(a.Pieces.SelectMany(p => p.Points), b.Pieces.SelectMany(p => p.Points));
        Assert.NotEqual(a.Pieces.SelectMany(p => p.Points), c.Pieces.SelectMany(p => p.Points));
    }
}
