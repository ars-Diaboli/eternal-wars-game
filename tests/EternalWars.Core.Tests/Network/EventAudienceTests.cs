using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;
using EternalWars.Core.Network;

namespace EternalWars.Core.Tests.Network;

/// <summary>Every event says who may learn of it, and a LAN host passes on only what it says (ADR-202).</summary>
public class EventAudienceTests
{
    private static readonly PlayerId[] NoBattle = [];

    public static IEnumerable<Type> EventTypes() =>
        new[] { typeof(GameState).Assembly, typeof(MapTemplate).Assembly, typeof(GameHost).Assembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(IEvent).IsAssignableFrom(t) && t is { IsAbstract: false, IsInterface: false })
            .OrderBy(t => t.FullName);

    private static IEnumerable<Type> Declaring(Audience audience) =>
        EventTypes().Where(t => PlayerViewFeed.EventShape.Of(t).Audience == audience);

    [Fact]
    public void EveryEvent_DeclaresItsAudience()
    {
        var undeclared = EventTypes().Where(t => PlayerViewFeed.EventShape.Of(t).Audience is null).Select(t => t.Name);

        Assert.True(!undeclared.Any(), $"Add [SeenBy(Audience...)] to: {string.Join(", ", undeclared)}");
    }

    [Fact]
    public void EveryOwnerEvent_NamesItsPlayer()
    {
        var unnamed = Declaring(Audience.Owner).Where(t => PlayerViewFeed.EventShape.Of(t).Owner is null).Select(t => t.Name);

        Assert.True(!unnamed.Any(), $"An Owner event needs a PlayerId property named Player or Owner: {string.Join(", ", unnamed)}");
    }

    [Fact]
    public void EveryWitnessEvent_NamesAHeroOrAnObject()
    {
        var aboutNothing = Declaring(Audience.Witnesses).Where(t => PlayerViewFeed.EventShape.Of(t).Subjects.Length == 0).Select(t => t.Name);

        Assert.True(!aboutNothing.Any(), $"A Witnesses event needs a HeroId or MapObjectId property: {string.Join(", ", aboutNothing)}");
    }

    [Fact]
    public void TheSpecialEvents_AreTheOnesTheHostDecides()
    {
        Assert.Equal(PlayerViewFeed.SpecialEvents.OrderBy(t => t.Name), Declaring(Audience.Special).OrderBy(t => t.Name));
    }

    [Fact]
    public void AnEventWithoutAnAudience_ReachesNoClient()
    {
        var feed = new PlayerViewFeed(TestWorld.Create("A...B"), TestWorld.Blue);

        Assert.False(feed.Shows(new UndeclaredEvent(), NoBattle));
    }

    [Fact]
    public void TheHostShowsEachEvent_ToItsAudience()
    {
        var state = TestWorld.Create("A...B");
        var blue = new PlayerViewFeed(state, TestWorld.Blue);
        var red = new PlayerViewFeed(state, TestWorld.Red);

        var turn = new TurnStarted(TestWorld.Red, state.Date);
        Assert.True(blue.Shows(turn, NoBattle));
        Assert.True(red.Shows(turn, NoBattle));

        var revealed = new TilesRevealed(TestWorld.Red, [new MapPosition(4, 0)]);
        Assert.False(blue.Shows(revealed, NoBattle));
        Assert.True(red.Shows(revealed, NoBattle));

        var variable = new MapVariableChanged("secret", 1);
        Assert.False(blue.Shows(variable, NoBattle));
        Assert.False(red.Shows(variable, NoBattle));

        var round = new BattleRoundStarted(2);
        Assert.False(blue.Shows(round, NoBattle));
        Assert.True(blue.Shows(round, [TestWorld.Blue]));
    }

    [Fact]
    public void ADismissedHero_IsToldOfToItsOwner_AndToThoseWhoSawItsTown()
    {
        var state = TestWorld.Create("............", "............", "............", "............", "............", "............", "............", "............", "A.........B.");
        var town = TestWorld.AddTown(state, TownIds.Haven, 0, 0, TestWorld.Blue);
        var blue = new PlayerViewFeed(state, TestWorld.Blue);
        var red = new PlayerViewFeed(state, TestWorld.Red);
        state.RemoveHero(state.GetHero(TestWorld.A)); // gone, and never sent to Red

        var fromTheMap = new HeroDismissed(TestWorld.A, TestWorld.Blue, null);
        Assert.True(blue.Shows(fromTheMap, NoBattle));
        Assert.False(red.Shows(fromTheMap, NoBattle));

        var fromTheGarrison = new HeroDismissed(TestWorld.A, TestWorld.Blue, town.Id);
        Assert.False(red.Shows(fromTheGarrison, NoBattle));
        state.Fog.RevealAll(TestWorld.Red);
        Assert.True(red.Shows(fromTheGarrison, NoBattle));
    }

    [Fact]
    public void ADefeatedHero_IsNamedOnlyToThoseWhoseViewHadIt()
    {
        var state = TestWorld.Create("A..............................B");
        var owner = new PlayerViewFeed(state, TestWorld.Blue);
        var stranger = new PlayerViewFeed(state, TestWorld.Red);
        owner.First();
        stranger.First();
        state.Fog.RevealAll(TestWorld.Red);
        var witness = new PlayerViewFeed(state, TestWorld.Red);
        witness.First();
        state.RemoveHero(state.GetHero(TestWorld.A)); // gone by the time the event is published

        var defeat = new HeroDefeated(TestWorld.A, TestWorld.Blue, "Alpha", Retreated: false, Town: null);
        Assert.True(owner.Shows(defeat, NoBattle));
        Assert.True(witness.Shows(defeat, NoBattle));
        Assert.False(stranger.Shows(defeat, NoBattle)); // it never saw the hero, so it does not learn the name
    }

    [Fact]
    public void AHeroBeatenInAGarrison_IsToldOfToItsOwner_AndToThoseWhoSeeItsTown()
    {
        var state = TestWorld.Create("............", "............", "............", "............", "............", "............", "............", "............", "..........B.");
        var town = TestWorld.AddTown(state, TownIds.Haven, 0, 0, TestWorld.Red); // taken by now: Blue's hero was in its garrison
        var owner = new PlayerViewFeed(state, TestWorld.Blue);
        var taker = new PlayerViewFeed(state, TestWorld.Red);
        var stranger = new PlayerViewFeed(state, new PlayerId(2));

        var defeat = new HeroDefeated(TestWorld.A, TestWorld.Blue, "Alpha", Retreated: false, town.Id);
        Assert.True(owner.Shows(defeat, NoBattle)); // though the town is out of its sight
        Assert.True(taker.Shows(defeat, NoBattle));
        Assert.False(stranger.Shows(defeat, NoBattle));
    }

    [Fact]
    public void AGovernorWhoIsGone_IsToldOfToTheTownsOwnerOnly()
    {
        var state = TestWorld.Create("............", "............", "............", "............", "............", "............", "............", "............", "A.........B.");
        var town = TestWorld.AddTown(state, TownIds.Haven, 0, 0, TestWorld.Blue);
        var owner = new PlayerViewFeed(state, TestWorld.Blue);
        var other = new PlayerViewFeed(state, TestWorld.Red);

        var vacant = new GovernorChanged(town.Id, new HeroId(99), null); // a garrison hero, gone by now: no view ever held it
        Assert.True(owner.Shows(vacant, NoBattle));
        state.Fog.RevealAll(TestWorld.Red);
        Assert.False(other.Shows(vacant, NoBattle)); // it sees the town, and would learn that a hero it never saw is gone
    }

    private sealed record UndeclaredEvent : IEvent;
}
