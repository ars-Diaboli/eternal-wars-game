using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// <see cref="BattleAi.ClosestPlacement"/> against the LINQ chains it replaced (eight of them, in three shapes): filter, order by the distance, the
/// walk, the row and the column, then take the first and keep it only when it is nearer than standing still.
/// </summary>
public sealed class ClosestPlacementTests
{
    /// <summary>A frenzied stack's walk, gathering, blocking and the siege walk to the moat: the filter, then the first or none, then the bound.</summary>
    private static CellPosition? Filtered(IReadOnlyDictionary<CellPosition, int> reach, Func<CellPosition, int?> distance, int below) =>
        reach.Where(r => distance(r.Key) is not null)
            .Select(r => (Position: r.Key, Length: r.Value, Gap: distance(r.Key)!.Value))
            .OrderBy(r => r.Gap).ThenBy(r => r.Length).ThenBy(r => r.Position.Y).ThenBy(r => r.Position.X)
            .Select(r => ((CellPosition Position, int Gap)?)(r.Position, r.Gap))
            .FirstOrDefault() is { } to && to.Gap < below ? to.Position : null;

    /// <summary>The frenzied stack's own shape: only the placements nearer than now, then the first.</summary>
    private static CellPosition? NearerFirst(IReadOnlyDictionary<CellPosition, int> reach, Func<CellPosition, int> distance, int below) =>
        reach.Select(r => (Position: r.Key, Length: r.Value, Gap: distance(r.Key)))
            .Where(r => r.Gap < below)
            .OrderBy(r => r.Gap).ThenBy(r => r.Length).ThenBy(r => r.Position.Y).ThenBy(r => r.Position.X)
            .Select(r => (CellPosition?)r.Position)
            .FirstOrDefault();

    /// <summary>The advance by gap or by steps round a cliff or wall, and the walk to the gate: the first (there always is one), then the bound.</summary>
    private static CellPosition? First(IReadOnlyDictionary<CellPosition, int> reach, Func<CellPosition, int?> distance, int below)
    {
        var best = reach.Where(r => distance(r.Key) is not null)
            .Select(r => (Position: r.Key, Length: r.Value, Steps: distance(r.Key)!.Value))
            .OrderBy(r => r.Steps).ThenBy(r => r.Length).ThenBy(r => r.Position.Y).ThenBy(r => r.Position.X)
            .First();
        return best.Steps < below ? best.Position : null;
    }

    [Fact]
    public void ClosestPlacement_PicksWhatEachFormerChainPicked()
    {
        var random = new GameRandom(20261130);
        for (var round = 0; round < 2000; round++)
        {
            // A reach of up to 40 placements on a 15 × 11 field, with walks and distances that tie often.
            var reach = new Dictionary<CellPosition, int>();
            var count = 1 + random.Next(40);
            while (reach.Count < count)
            {
                reach[new CellPosition(random.Next(15), random.Next(11))] = random.Next(6);
            }

            var gaps = reach.Keys.ToDictionary(p => p, _ => random.Next(8));
            var left = reach.Keys.Where(_ => random.Next(4) == 0).ToHashSet();
            var below = random.Next(9);
            int? Distance(CellPosition p) => left.Contains(p) ? null : gaps[p];

            Assert.Equal(Filtered(reach, Distance, below), BattleAi.ClosestPlacement(reach, Distance, below));
            Assert.Equal(NearerFirst(reach, p => gaps[p], below), BattleAi.ClosestPlacement(reach, p => gaps[p], below));
            if (reach.Keys.Any(p => !left.Contains(p)))
            {
                Assert.Equal(First(reach, Distance, below), BattleAi.ClosestPlacement(reach, Distance, below));
            }
        }
    }

    [Fact]
    public void ClosestPlacement_BreaksTiesByWalkThenRowThenColumn()
    {
        var reach = new Dictionary<CellPosition, int> { [new(5, 5)] = 3, [new(4, 5)] = 2, [new(6, 4)] = 2, [new(3, 4)] = 2, [new(0, 0)] = 1 };
        int? Gap(CellPosition p) => p == new CellPosition(0, 0) ? 9 : 1;

        Assert.Equal(new CellPosition(3, 4), BattleAi.ClosestPlacement(reach, Gap));
        Assert.Null(BattleAi.ClosestPlacement(reach, Gap, below: 1));
        Assert.Null(BattleAi.ClosestPlacement(reach, _ => null));
    }
}
