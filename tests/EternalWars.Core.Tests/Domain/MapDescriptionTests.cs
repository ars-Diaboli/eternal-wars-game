using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>What the status bar and the hover card say about the thing under the pointer, worded by who owns it (ADR-309, ADR-755).</summary>
public class MapDescriptionTests
{
    // Blue's A at (0, 4), Red's B at (19, 4); three ore pits at the top: Blue's, Red's and nobody's.
    private static GameState Mines(out Mine own, out Mine enemy, out Mine free)
    {
        var state = Create([.. Enumerable.Repeat(new string('.', 20), 4), "A..................B", .. Enumerable.Repeat(new string('.', 20), 6)]);
        own = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 1, 0);
        enemy = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 7, 0);
        free = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 13, 0);
        (own.Owner, enemy.Owner) = (Blue, Red);
        return state;
    }

    private static MapDescription At(GameState state, MapObject mapObject) => MapDescriptions.At(state, Blue, mapObject.VisitPosition)!;

    [Fact]
    public void AMine_SaysWhatItGives_AndYours_OnlyToItsOwner()
    {
        var state = Mines(out var own, out var enemy, out var free);
        Start(state);

        Assert.Equal(new MapDescription("Ore pit", null, "Yours: +2 ore a day"), At(state, own));
        Assert.Equal(new MapDescription("Ore pit", "Red", "+2 ore a day"), At(state, enemy)); // the card names the owner
        Assert.Equal(new MapDescription("Ore pit", null, "+2 ore a day"), At(state, free));
    }

    [Fact]
    public void TheHoverCard_ShowsTheNameAndTheOwner_OnlyOfWhatAnotherPlayerHolds()
    {
        var state = Mines(out var own, out var enemy, out var free);
        Start(state);

        Assert.True(At(state, enemy).HasCard);
        Assert.Equal(["Ore pit", "Owner: Red"], At(state, enemy).CardLines);
        Assert.All([At(state, own), At(state, free)], without =>
        {
            Assert.False(without.HasCard);
            Assert.Empty(without.CardLines);
        });
    }

    [Fact]
    public void ACapturedMine_ChangesItsWording()
    {
        var state = Mines(out _, out _, out var free);
        var session = Start(state);

        Assert.True(session.MoveTo(A, free.VisitPosition).Arrived);

        var said = MapDescriptions.Of(state, Blue, free); // its visit cell now shows the hero
        Assert.Equal((Blue as PlayerId?, null, "Yours: +2 ore a day"), (free.Owner, said.Holder, said.Status));
    }

    [Fact]
    public void ADwelling_TellsItsOwnerHowManyWait()
    {
        var state = Mines(out _, out _, out _);
        var own = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 1, 6);
        var free = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 7, 6);
        var enemy = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 13, 6);
        (own.Owner, enemy.Owner) = (Blue, Red);
        Start(state);
        (own.Available, enemy.Available) = (4, 9);
        var creature = state.Creatures.Get(own.Creature).Name;

        Assert.Equal($"Yours: 4 {creature} waiting", At(state, own).Status);
        Assert.Equal($"Recruits {creature}", At(state, free).Status);
        Assert.Equal($"Recruits {creature}", At(state, enemy).Status); // no count: only the owner sees it
    }

    [Fact]
    public void TownsAndHeroes_SayWhoseTheyAre()
    {
        var state = Mines(out _, out _, out _);
        var town = AddTown(state, TownIds.Haven, 12, 4, Red);
        Start(state);
        var b = state.GetHero(B);

        Assert.Equal(new MapDescription(town.Name, null, "Owner: Red"), At(state, town)); // the status bar names the owner: no card
        town.Owner = Blue;
        Assert.Equal(new MapDescription(town.Name, null, "Yours"), At(state, town));
        town.Owner = null;
        Assert.Equal(new MapDescription(town.Name, null, "Yours when captured"), At(state, town));
        Assert.Equal(new MapDescription(state.GetHero(A).Name, null, "Your hero"), MapDescriptions.At(state, Blue, state.GetHero(A).Position));
        Assert.Equal(new MapDescription(b.Name, null, "Owner: Red"), MapDescriptions.At(state, Blue, b.Position));
    }

    [Fact]
    public void AProvider_SaysWhatThisWeekBrings_AndAGarrison_OnlyWhoseItIs()
    {
        var state = Mines(out _, out _, out _);
        var wheel = Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 1, 6);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 7, 6);
        (wheel.Owner, garrison.Owner) = (Blue, Red);
        Start(state);

        Assert.Equal(new MapDescription("Water wheel", null, "Yours: This week: 500 gold"), At(state, wheel));
        Assert.Equal(new MapDescription("Garrison", null, "Owner: Red"), At(state, garrison));
    }

    [Fact]
    public void WhatCannotBeOwned_AndTheBareGround_HaveNoHoverCard_AndTheFogHidesTheRest()
    {
        var state = Mines(out _, out _, out var free);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 3, 6);
        Start(state, revealAll: false);

        var shown = MapDescriptions.At(state, Blue, pile.VisitPosition)!;
        Assert.Equal(new MapDescription(pile.Definition.Name, null, "A pile of gold."), shown);
        Assert.False(shown.HasCard);
        Assert.Null(MapDescriptions.At(state, Blue, free.Position)); // not yet explored
        var grass = MapDescriptions.At(state, Blue, new MapPosition(0, 5))!;
        Assert.Equal(("Grass", false), (grass.Name, grass.HasCard));
    }

    [Fact]
    public void AMineUnderTheFog_ShowsAsLastSeen()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 2), new string('.', 20), new string('.', 20), "A..................B", new string('.', 20));
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 8, 0);
        mine.Owner = Red;
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, new MapPosition(5, 2)).Arrived);
        session.MoveTo(A, new MapPosition(0, 2));

        var old = MapDescriptions.At(state, Blue, mine.Position)!;
        Assert.Equal(new MapDescription("Ore pit", "Red", "Last seen on Day 1"), old); // the status bar has the day, the card stays the same
        Assert.Equal(["Ore pit", "Owner: Red"], old.CardLines);
        session.EndTurn();
        session.EndTurn();
        Assert.Equal(old, MapDescriptions.At(state, Blue, mine.Position));
        Assert.True(session.MoveTo(A, new MapPosition(5, 2)).Arrived);
        Assert.Equal("+2 ore a day", MapDescriptions.At(state, Blue, mine.Position)!.Status);
        session.EndTurn();
        session.EndTurn();
        Assert.True(session.MoveTo(A, new MapPosition(0, 2)).Arrived);
        Assert.Equal("Last seen on Day 3", MapDescriptions.At(state, Blue, mine.Position)!.Status);
    }

    [Fact]
    public void AGarrisonUnderTheFog_HasACardForItsOwner_SinceTheStatusBarTellsTheDay()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 2), new string('.', 20), new string('.', 20), "A..................B", new string('.', 20));
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 8, 0);
        garrison.Owner = Red;
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, new MapPosition(5, 2)).Arrived);
        Assert.Equal(new MapDescription("Garrison", null, "Owner: Red"), MapDescriptions.At(state, Blue, garrison.Position));

        session.MoveTo(A, new MapPosition(0, 2));
        garrison.Owner = Blue; // changed out of sight: the card still names who held it when it was last seen

        var old = MapDescriptions.At(state, Blue, garrison.Position)!;
        Assert.Equal(new MapDescription("Garrison", "Red", "Last seen on Day 1"), old);
        Assert.Equal(["Garrison", "Owner: Red"], old.CardLines);
    }

    [Fact]
    public void WhatNobodyOrTheViewerHeldWhenLastSeen_HasNoHoverCard()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 2), new string('.', 20), new string('.', 20), "A..................B", new string('.', 20));
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 8, 0);
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, new MapPosition(5, 2)).Arrived);
        session.MoveTo(A, new MapPosition(0, 2));
        mine.Owner = Red; // taken out of Blue's sight: neither the card nor the status bar tells

        var old = MapDescriptions.At(state, Blue, mine.Position)!;
        Assert.Equal(new MapDescription("Ore pit", null, "Last seen on Day 1"), old);
        Assert.False(old.HasCard);

        state.Memory.Set(Blue, KnownObject.Of(mine) with { Owner = Blue, LastSeenDay = 1 }); // the same for a mine that was Blue's until then
        Assert.Equal(old, MapDescriptions.At(state, Blue, mine.Position));
    }
}
