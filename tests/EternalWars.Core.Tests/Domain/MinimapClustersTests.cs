using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class MinimapClustersTests
{
    [Fact]
    public void TheSelectedHeroLeadsTheGroupAndKeepsItsOwnAnchor()
    {
        var state = Create("..........", "..........", "...AB.....", "..........", "..........");
        var marks = Minimap.Pictograms(state, null, 0);

        var group = Assert.Single(MinimapClusters.Arrange(marks, [B], 6, 60, 30));

        Assert.True(group.Selected);
        Assert.Equal(B, group.Leader.Hero);
        Assert.Equal(2, group.Count);
        Assert.Equal((27f, 15f), (group.X, group.Y));
    }

    [Fact]
    public void VisibleSitesLeadRememberedOnesAndSeparateAsTheMapGrows()
    {
        var mine = new MinimapPictogram(10, 10, MinimapPictogramKind.Mine, Blue);
        var town = new MinimapPictogram(10, 14, MinimapPictogramKind.Town, Red, Remembered: true);

        var group = Assert.Single(MinimapClusters.Arrange([town, mine], [], 2, 80, 80));
        Assert.Equal(mine, group.Leader);
        Assert.Equal(2, group.Count);
        var separate = MinimapClusters.Arrange([town, mine], [], 6, 240, 240);
        Assert.Equal(2, separate.Count);
        Assert.All(separate, mark => Assert.Equal(1, mark.Count));
    }

    [Fact]
    public void AGuardBetweenTwoTownsJoinsTheNearerOneWithoutMovingEitherTown()
    {
        var first = new MinimapPictogram(10, 10, MinimapPictogramKind.Town, Blue);
        var second = new MinimapPictogram(15, 10, MinimapPictogramKind.Town, Red);
        var guard = new MinimapPictogram(13, 10, MinimapPictogramKind.Guard, null);

        var groups = MinimapClusters.Arrange([guard, first, second], [], 4, 120, 120);

        Assert.Equal([(42f, 1), (62f, 2)], groups.Select(g => (g.X, g.Count)));
    }

    [Fact]
    public void DenseMarkersStayInsideTheMapAndNeverOverlapEvenAtTheCorners()
    {
        var marks = (from y in Enumerable.Range(0, 40)
                     from x in Enumerable.Range(0, 60)
                     select new MinimapPictogram(x, y, MinimapPictogramKind.Guard, null)).ToList();
        marks.Add(new MinimapPictogram(0, 0, MinimapPictogramKind.Hero, Blue, A));

        var groups = MinimapClusters.Arrange(marks, [A], 2, 120, 80);

        Assert.Equal(marks.Count, groups.Sum(group => group.Count));
        Assert.Single(groups, group => group.Selected);
        for (var i = 0; i < groups.Count; i++)
        {
            var group = groups[i];
            var radius = group.Side / 2;
            Assert.InRange(group.X, radius, 120 - radius);
            Assert.InRange(group.Y, radius, 80 - radius);
            foreach (var other in groups.Skip(i + 1))
            {
                var separation = Math.Max(Math.Abs(group.X - other.X), Math.Abs(group.Y - other.Y));
                Assert.True(separation >= (group.Side + other.Side) / 2);
            }
        }
    }
}
