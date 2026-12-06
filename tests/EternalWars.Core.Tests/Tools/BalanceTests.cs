using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Tools.Sim;
using EternalWars.Tools.Sim.Commands;

namespace EternalWars.Core.Tests.Tools;

/// <summary>The sim's automated AI-vs-AI balance runs (ADR-495): the schedule, the intervals, the report, and that a game repeats exactly.</summary>
public sealed class BalanceTests
{
    [Fact]
    public void TheSchedule_PlaysEveryOrderedPairing_OncePerSeed_MirrorsOnlyWhenAsked()
    {
        string[] factions = [TownIds.Haven, TownIds.Inferno, TownIds.Academy];

        var games = Balance.Schedule(factions, seeds: 2, firstSeed: 7, mirrors: false);
        var withMirrors = Balance.Schedule(factions, seeds: 2, firstSeed: 7, mirrors: true);

        Assert.Equal(12, games.Count);
        Assert.Equal(18, withMirrors.Count);
        Assert.Equal(Enumerable.Range(0, 12), games.Select(g => g.Index));
        Assert.Equal([7UL, 8UL], games.Select(g => g.Seed).Distinct());
        Assert.All(games.GroupBy(g => g.Seed), round => Assert.Equal(6, round.Select(g => (g.First, g.Second)).Distinct().Count()));
        Assert.DoesNotContain(games, g => g.First == g.Second);
    }

    [Theory]
    [InlineData(0, 0, 0.0, 1.0)]
    [InlineData(50, 100, 0.404, 0.596)]
    [InlineData(10, 10, 0.722, 1.0)]
    [InlineData(0, 10, 0.0, 0.278)]
    public void TheInterval_IsWilsons95(int wins, int games, double low, double high)
    {
        var (lo, hi) = Balance.Interval(wins, games);

        Assert.Equal(low, lo, 0.002);
        Assert.Equal(high, hi, 0.002);
    }

    [Fact]
    public void TheReport_MarksAFactionWhoseIntervalLeavesOut50_AndCountsTheSeats()
    {
        var results = Enumerable.Range(0, 10).Select(i =>
        {
            var game = new BalanceGame(i, (ulong)i, i % 2 == 0 ? TownIds.Haven : TownIds.Inferno, i % 2 == 0 ? TownIds.Inferno : TownIds.Haven);
            return new BalanceResult(game, game.First == TownIds.Haven ? 0 : 1, 30, true, [Standing(500), Standing(0)], 0);
        }).ToList();

        var report = Balance.Report(results, [TownIds.Haven, TownIds.Inferno]);

        Assert.Contains("Haven                 10    10     0", report, StringComparison.Ordinal);
        Assert.Contains("strong", report, StringComparison.Ordinal);
        Assert.Contains("weak", report, StringComparison.Ordinal);
        Assert.Contains("first seat won 5 of 10 decided games", report, StringComparison.Ordinal);
        Assert.Contains("10/10", report, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUndecidedGame_IsAheadForTheSeatWithTheFarBiggerArmy()
    {
        var game = new BalanceGame(0, 1, TownIds.Haven, TownIds.Inferno);

        Assert.Equal(1, new BalanceResult(game, null, 120, false, [Standing(100), Standing(150)], 0).Ahead);
        Assert.Null(new BalanceResult(game, null, 120, false, [Standing(100), Standing(149)], 0).Ahead);
        Assert.Null(new BalanceResult(game, 0, 50, true, [Standing(10), Standing(900)], 0).Ahead);
    }

    [Fact]
    public void AGame_RepeatsExactly_ByItsSeedAndFactions()
    {
        var sim = new SimContext(GameContent(), AiWeights.Default, []);
        var template = SimContext.LoadTemplate("duel");
        var game = new BalanceGame(0, 3, TownIds.Necropolis, TownIds.Stronghold);

        var first = Balance.Play(sim, template, template.Sizes.Min(), game, days: 3);
        var second = Balance.Play(sim, template, template.Sizes.Min(), game, days: 3);

        Assert.Null(first.Error);
        Assert.Equal((first.Winner, first.Day, first.Finished), (second.Winner, second.Day, second.Finished));
        Assert.Equal(first.End, second.End);
        Assert.Equal(2, first.End.Count);
        Assert.All(first.End, e => Assert.True(e.Army > 0));
    }

    [Fact]
    public void TheFactions_AreCheckedByName()
    {
        Assert.Equal([TownIds.Haven, TownIds.Dungeon], BalanceCommand.Factions("Haven, dungeon"));
        Assert.Equal(SimContext.PlayableTowns, BalanceCommand.Factions(null));
        Assert.Contains("no faction elves", Assert.Throws<UsageException>(() => BalanceCommand.Factions("haven,elves")).Message, StringComparison.Ordinal);
    }

    private static WeekRecord Standing(long army) => new(1, army, 0, 0, 0, 0);

    private static ContentCatalogs GameContent() => ContentCatalogs.Default;
}
