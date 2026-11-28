using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The exchange's revert (HXS-5) and the exchange in a town (HXS-6), ADR-407: <see cref="RevertExchangeCommand"/> puts both heroes back as they
/// stood when the exchange opened; <see cref="OpenTownExchangeCommand"/> opens the exchange of a town's visitor and garrison hero.
/// </summary>
public class ExchangeRevertTests
{
    private static readonly CreatureId Footman = BuiltInCreatures.Footman;
    private static readonly CreatureId Archer = BuiltInCreatures.Archer;

    private static CreatureStack S(CreatureId creature, int count) => new(creature, count);

    /// <summary>A and C of Blue met: A wears the conjuring pieces and an axe, carries a band; C has archers and a ballista.</summary>
    private static (GameSession Session, Hero A, Hero C) Meeting()
    {
        var state = Create("AC.B");
        var a = state.GetHero(A);
        a.Army.Set(0, S(Footman, 10));
        a.Army.Set(1, S(Archer, 3));
        a.Artifacts.ReplaceWith(["ring-of-conjuring", "collar-of-conjuring", "cape-of-conjuring", "centaurs-ax"], ["iron-band"], state.Artifacts);
        state.RefreshArtifacts(a);
        var c = state.GetHero(C);
        c.Army.Set(0, S(Archer, 6));
        c.SetWarMachines([WarMachineSlot.Offensive, WarMachineSlot.Tent]);
        a.SetWarMachines([]);
        var session = Start(state);
        session.Step(A, Direction.East);
        Assert.IsType<HeroExchangeDecision>(state.PendingDecision);
        return (session, a, c);
    }

    private static string Picture(Hero hero) =>
        $"{string.Join(",", hero.Army.Slots)}|{string.Join(",", hero.WarMachines.Order())}|{hero.Artifacts}|{hero.TotalSpellPower}|{hero.TotalAttack}";

    [Fact]
    public void Revert_AfterMixedMoves_PutsBothHeroesBackAsTheyStoodWhenTheExchangeOpened()
    {
        var (session, a, c) = Meeting();
        var before = (Picture(a), Picture(c));

        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.GiveAll, ArmyRef.OfHero(C))).ThrowIfRejected();
        session.Execute(new AssembleRelicCommand(Blue, A, "ring-of-the-magi")).ThrowIfRejected();
        session.Execute(new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.All)).ThrowIfRejected();
        session.Execute(new GiveWarMachinesCommand(Blue, C, A)).ThrowIfRejected();
        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(C), 0, ArmyArrangement.Spread)).ThrowIfRejected();
        Assert.NotEqual(before, (Picture(a), Picture(c)));
        var events = new List<IEvent>();
        session.Events.Subscribe<ArmyChanged>(events.Add);
        session.Events.Subscribe<ExchangeReverted>(events.Add);

        session.Execute(new RevertExchangeCommand(Blue)).ThrowIfRejected();

        Assert.Equal(before, (Picture(a), Picture(c)));
        Assert.Equal(3, a.TotalSpellPower); // the pieces are back, each worn, and the bonuses follow
        Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision); // the exchange stays open
        Assert.Equal([A, C], events.OfType<ArmyChanged>().Select(e => e.Hero));
        Assert.Equal(new ExchangeReverted(A, C), events[^1]);
    }

    [Fact]
    public void Revert_IsRefused_UntilSomethingHasChanged_AndAgainOnceBack()
    {
        var (session, a, _) = Meeting();
        var decision = Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        Assert.False(decision.HasChanged(session.State));
        Assert.Contains("Nothing has changed", session.Execute(new RevertExchangeCommand(Blue)).Error);

        session.Execute(new UnequipArtifactCommand(Blue, A, "centaurs-ax")).ThrowIfRejected();
        Assert.True(decision.HasChanged(session.State));
        session.Execute(new RevertExchangeCommand(Blue)).ThrowIfRejected();
        Assert.Contains("Nothing has changed", session.Execute(new RevertExchangeCommand(Blue)).Error);
        Assert.Equal(["centaurs-ax"], a.Artifacts.Worn(ArtifactSlot.Weapon));
    }

    [Fact]
    public void Revert_OnlyWithItsExchangeOpen_AndOnlyArmiesThatMovedAreAnnounced()
    {
        var (session, _, c) = Meeting();
        session.Execute(new GiveArtifactCommand(Blue, A, "iron-band", C)).ThrowIfRejected();
        var armies = new List<ArmyChanged>();
        session.Events.Subscribe<ArmyChanged>(armies.Add);
        session.Execute(new RevertExchangeCommand(Blue)).ThrowIfRejected();
        Assert.Empty(armies);
        Assert.Empty(c.Artifacts.Backpack);

        session.Execute(new CompleteExchangeCommand(Blue)).ThrowIfRejected();
        Assert.Contains("No hero exchange", session.Execute(new RevertExchangeCommand(Blue)).Error);
    }

    [Fact]
    public void TheDecision_IsEqualAndWrittenByWhoTradesWhere_SoOlderRecordsKeepTheirDigest()
    {
        var (session, _, _) = Meeting();
        var decision = Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        Assert.Equal(new HeroExchangeDecision(A, C), decision);
        Assert.Equal($"HeroExchangeDecision {{ Hero = {A}, Other = {C} }}", decision.ToString());
        Assert.Equal(2, decision.Opened.Count);
        Assert.Equal([A, C], decision.Opened.Select(s => s.Hero));
        Assert.NotEqual(decision, new HeroExchangeDecision(A, C) { Town = new MapObjectId(7) });
    }

    [Fact]
    public void TheSnapshot_CrossesToALanClient_WithTheDecision()
    {
        var (session, _, _) = Meeting();
        var decision = Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        var codec = new EternalWars.Core.Network.StateCodec(session.State);
        var back = Assert.IsType<HeroExchangeDecision>(codec.Read<PendingDecision>(System.Text.Json.Nodes.JsonNode.Parse(codec.Write<PendingDecision>(decision)!.ToJsonString())));
        Assert.Equal(decision.Opened, back.Opened);
        Assert.False(back.HasChanged(session.State));
    }

    [Fact]
    public void ARevertedExchange_ReplaysFromTheRecord_ToTheSameState()
    {
        var setup = Create("AC.B");
        var a = setup.GetHero(A);
        a.Army.Set(1, S(Archer, 3));
        a.Artifacts.ReplaceWith(["centaurs-ax"], ["iron-band"], setup.Artifacts);
        var map = EternalWars.Core.Data.Maps.MapConverter.ToDocument(setup);
        var session = new GameSession(EternalWars.Core.Data.Maps.MapConverter.ToGameState(map));
        session.Start();
        session.Step(A, Direction.East);
        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.GiveAll, ArmyRef.OfHero(C))).ThrowIfRejected();
        session.Execute(new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.All)).ThrowIfRejected();
        session.Execute(new RevertExchangeCommand(Blue)).ThrowIfRejected();
        session.Execute(new GiveArtifactCommand(Blue, A, "iron-band", C)).ThrowIfRejected();

        var json = EternalWars.Core.Data.Records.GameRecordSerializer.Serialize(EternalWars.Core.Data.Records.GameReplay.Record(map, session));
        var replayed = EternalWars.Core.Data.Records.GameReplay.Replay(EternalWars.Core.Data.Records.GameRecordSerializer.Deserialize(json));

        Assert.Contains("\"type\": \"revertExchange\"", json);
        Assert.Equal(GameStateDigest.Describe(session.State), GameStateDigest.Describe(replayed.State));
        Assert.Equal(["centaurs-ax"], replayed.State.GetHero(A).Artifacts.Worn(ArtifactSlot.Weapon));
    }

    [Fact]
    public void TheNewCommands_RoundTripThroughRecordsAndLanMessages()
    {
        var options = EternalWars.Core.Data.Records.GameRecordSerializer.CreateOptions();
        foreach (var command in new GameCommand[] { new RevertExchangeCommand(Blue), new OpenTownExchangeCommand(Blue, new MapObjectId(4)) })
        {
            var json = System.Text.Json.JsonSerializer.Serialize(command, options);
            Assert.Equal(command, System.Text.Json.JsonSerializer.Deserialize<GameCommand>(json, options));
        }
    }

    // The exchange in a town -------------------------------------------------------------------------------------

    /// <summary>A Haven town at (0, 0), its entrance at (3, 6): A leads its garrison (8 footmen), C visits with 6 archers.</summary>
    private static (GameSession Session, Town Town, Hero Inside, Hero Visitor) TownWithTwoHeroes()
    {
        var state = Create(
            "............",
            "............",
            "............",
            "............",
            "............",
            "............",
            "...A.C......",
            "............",
            "...B........",
            "............");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var inside = state.GetHero(A);
        inside.Army.Set(0, null);
        state.RemoveHero(inside);
        town.GarrisonHero = inside;
        town.Garrison.Set(0, S(Footman, 8));
        inside.Artifacts.ReplaceWith(["centaurs-ax"], [], state.Artifacts);
        state.RefreshArtifacts(inside);
        inside.SetWarMachines([WarMachineSlot.Tent]);
        var visitor = state.GetHero(C);
        visitor.Position = town.VisitPosition;
        visitor.Army.Set(0, S(Archer, 6));
        visitor.SetWarMachines([]);
        return (Start(state), town, inside, visitor);
    }

    [Fact]
    public void ATownsExchange_OpensForItsVisitorAndGarrisonHero_WithTheGarrisonAsTheGarrisonHerosArmy()
    {
        var (session, town, inside, visitor) = TownWithTwoHeroes();

        session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).ThrowIfRejected();

        var decision = Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        Assert.Equal(new HeroExchangeDecision(visitor.Id, inside.Id) { Town = town.Id }, decision);
        Assert.Equal(town.Id, decision.Opened[1].Garrison);
        Assert.Equal(S(Footman, 8), decision.Opened[1].Army[0]);
        Assert.Contains("pending decision", session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).Error);
    }

    [Fact]
    public void InATownsExchange_TheGarrisonTrades_AndARevertPutsTheGarrisonBack()
    {
        var (session, town, inside, visitor) = TownWithTwoHeroes();
        session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).ThrowIfRejected();
        var garrison = ArmyRef.OfTown(town.Id, TownArmy.Garrison);
        var visiting = ArmyRef.OfTown(town.Id, TownArmy.VisitingHero);

        session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.GiveAll, visiting)).ThrowIfRejected();
        session.Execute(new MoveTownStackCommand(Blue, town.Id, TownArmy.VisitingHero, 1, TownArmy.Garrison, 3, 2)).ThrowIfRejected();
        session.Execute(new GiveArtifactCommand(Blue, inside.Id, "centaurs-ax", visitor.Id, Wear: true)).ThrowIfRejected();
        session.Execute(new GiveWarMachinesCommand(Blue, inside.Id, visitor.Id)).ThrowIfRejected();
        Assert.Equal(S(Footman, 2), town.Garrison[3]);
        Assert.Equal(["centaurs-ax"], visitor.Artifacts.Worn(ArtifactSlot.Weapon));
        Assert.Contains(WarMachineSlot.Tent, visitor.WarMachines);
        var garrisons = new List<GarrisonChanged>();
        session.Events.Subscribe<GarrisonChanged>(garrisons.Add);

        session.Execute(new RevertExchangeCommand(Blue)).ThrowIfRejected();

        Assert.Equal(Army.Of(S(Footman, 8)).Slots, town.Garrison.Slots);
        Assert.Equal(Army.Of(S(Archer, 6)).Slots, visitor.Army.Slots);
        Assert.True(inside.Army.IsEmpty); // the garrison hero's own army stays empty: the garrison is its army
        Assert.Equal(["centaurs-ax"], inside.Artifacts.Worn(ArtifactSlot.Weapon));
        Assert.Equal(inside.Attack + 2, inside.TotalAttack);
        Assert.Equal([WarMachineSlot.Tent], inside.WarMachines);
        Assert.Equal(town.Id, Assert.Single(garrisons).Town);
    }

    [Fact]
    public void InATownsExchange_NoStackMovesIntoTheGarrisonHerosOwnArmy()
    {
        var (session, town, inside, visitor) = TownWithTwoHeroes();
        session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).ThrowIfRejected();
        var armies = session.Armies; // past the session's own check, the army's rule refuses too

        var refusal = Assert.Throws<CommandRefusedException>(() => armies.MoveStack(Blue, visitor.Id, 0, inside.Id, 0, null));

        Assert.Contains("garrison", refusal.Message, StringComparison.Ordinal);
        Assert.True(inside.Army.IsEmpty);
        Assert.Contains("Unknown hero", session.Execute(new MoveStackCommand(Blue, visitor.Id, 0, inside.Id, 0)).Error);
    }

    [Fact]
    public void ARevert_IsRefused_ForAnotherPlayer()
    {
        var (session, _, _) = Meeting();
        Assert.NotNull(session.Execute(new RevertExchangeCommand(Red)).Error); // not its turn
        var refusal = Assert.Throws<CommandRefusedException>(() => session.ObjectDecisions.RevertExchange(Red)); // nor its exchange
        Assert.Contains("not", refusal.Message, StringComparison.Ordinal);
        Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
    }

    [Fact]
    public void ATownsExchange_CrossesToALanClient_WithItsTownAndSnapshot()
    {
        var (session, town, _, _) = TownWithTwoHeroes();
        session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).ThrowIfRejected();
        var decision = Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        var codec = new EternalWars.Core.Network.StateCodec(session.State);

        var copy = Assert.IsType<HeroExchangeDecision>(codec.Read<PendingDecision>(codec.Write<PendingDecision>(decision)));

        Assert.Equal(town.Id, copy.Town);
        Assert.Equal(decision.Opened, copy.Opened);
    }

    [Fact]
    public void ATownsExchange_IsRefused_WithoutBothHeroes()
    {
        var (session, town, _, visitor) = TownWithTwoHeroes();
        visitor.Position = new MapPosition(5, 6);
        Assert.Contains("No own hero is visiting", session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).Error);

        visitor.Position = town.VisitPosition;
        town.GarrisonHero = null;
        Assert.Contains("no garrison hero", session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).Error);
        Assert.Contains("is not a town", session.Execute(new OpenTownExchangeCommand(Blue, new MapObjectId(999))).Error);
        Assert.Null(session.State.PendingDecision);
    }

    [Fact]
    public void OnlyTheTownsOwnExchange_LetsItsArmiesMove()
    {
        var (session, town, _, _) = TownWithTwoHeroes();
        session.Execute(new OpenTownExchangeCommand(Blue, town.Id)).ThrowIfRejected();
        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfTown(town.Id, TownArmy.Garrison), 0, ArmyArrangement.SplitOne)).ThrowIfRejected();
        Assert.Contains("pending decision", session.Execute(new EnterGarrisonCommand(Blue, town.Id)).Error);
        session.Execute(new CompleteExchangeCommand(Blue)).ThrowIfRejected();
        Assert.Null(session.State.PendingDecision);

        session.State.PendingDecision = new HeroExchangeDecision(C, A); // the same heroes, but not as the town's exchange
        Assert.Contains("pending decision", session.Execute(new MoveTownStackCommand(Blue, town.Id, TownArmy.Garrison, 0, TownArmy.Garrison, 2, 1)).Error);
        Assert.Contains("pending decision", session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfTown(town.Id, TownArmy.Garrison), 0, ArmyArrangement.SplitOne)).Error);
    }
}
