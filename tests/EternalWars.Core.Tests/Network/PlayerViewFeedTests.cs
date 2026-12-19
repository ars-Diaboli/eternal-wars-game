using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;
using EternalWars.Core.Network;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// A client's view feed (ADR-193) looks again only at what the events since its last update name, unless one of them may change more: what it
/// sends is always what looking at every piece sends.
/// </summary>
public class PlayerViewFeedTests
{
    [Fact]
    public void BattleOnlyEventsDoNotInvalidateAnUninvolvedView()
    {
        var state = TestWorld.Create("A..B");
        TestWorld.Start(state);
        var feed = new PlayerViewFeed(state, TestWorld.Blue);
        feed.First();
        feed.Capture(new BattleUnitLeftKeep(1), [TestWorld.Red]);
        Assert.Null(feed.Next());
        Assert.Equal(1, feed.PartialUpdates);
    }

    [Theory]
    [InlineData("ffa-4", 4, FogMode.PermanentReveal, 31UL)]
    [InlineData("ffa-4", 4, FogMode.ShroudWithRefog, 7UL)]
    [InlineData("duel", 2, FogMode.PermanentReveal, 5UL)]
    public void AComputerGame_EachUpdate_IsWhatLookingAtEveryPieceSends(string template, int count, FogMode fog, ulong seed)
    {
        var players = Enumerable.Range(0, count).Select(i => new PlayerSetup(i, $"P{i}", false, "haven")).ToList();
        var (state, _) = MapGenerator.Build(BuiltInTemplates.Find(template)!, 72, seed, players, new GameOptions(fog));
        var session = new GameSession(state);
        session.Start();
        var feeds = state.Players.Select(p => (Partial: new PlayerViewFeed(state, p.Id), Whole: new PlayerViewFeed(state, p.Id) { LooksAtEverything = true }))
            .ToList();
        foreach (var (partial, whole) in feeds)
        {
            Assert.Equal(Wire(whole.First()), Wire(partial.First()));
        }

        // The sides of the battle each turn fights, as the host keeps them.
        var sides = new Dictionary<int, HashSet<PlayerId>>();
        var updates = 0;
        session.Events.Subscribe<IEvent>(e =>
        {
            var turn = state.SlotPlayer?.Value ?? -1;
            if (state.Battle is { } battle)
            {
                sides[turn] = [.. new[] { battle.Attacker.Owner, battle.Defender.Owner }.OfType<PlayerId>()];
            }

            foreach (var (partial, whole) in feeds)
            {
                partial.Capture(e, sides.GetValueOrDefault(turn) ?? []);
                whole.Capture(e, sides.GetValueOrDefault(turn) ?? []);
            }

            // The host sends the updates between commands.
            if (e is CommandExecuted executed)
            {
                foreach (var (partial, whole) in feeds)
                {
                    var expected = Wire(whole.Next());
                    var sent = Wire(partial.Next());
                    Assert.True(expected == sent, $"Day {state.Date.AbsoluteDay}, after {executed.Command}: player {partial.Viewer.Value} was sent\n{sent}\ninstead of\n{expected}");
                    updates++;
                }
            }
        });

        new AdventureAi(session).PlayTurns(limit: count * 10);

        Assert.True(state.Date.AbsoluteDay >= 8, $"The game ended on day {state.Date.AbsoluteDay}.");
        Assert.True(feeds.Sum(f => f.Partial.PartialUpdates) > updates / 2, $"Only {feeds.Sum(f => f.Partial.PartialUpdates)} of {updates} updates were partial.");
    }

    private static string? Wire(ViewUpdate? update) => update is null ? null : System.Text.Encoding.UTF8.GetString(NetSerializer.Serialize(update));
}
