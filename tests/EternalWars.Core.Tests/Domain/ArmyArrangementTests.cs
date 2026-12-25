using EternalWars.Core.Domain.Armies;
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

/// <summary>The army row's quick arrangements (ADR-407): the pure planner per arrangement, then <see cref="ArrangeArmyCommand"/> on heroes and towns.</summary>
public class ArmyArrangementTests
{
    private static readonly CreatureId Footman = BuiltInCreatures.Footman;
    private static readonly CreatureId Archer = BuiltInCreatures.Archer;
    private static readonly CreatureId Imp = BuiltInCreatures.Imp;
    private static readonly CreatureId Devil = BuiltInCreatures.Devil;

    private static CreatureStack S(CreatureId creature, int count) => new(creature, count);

    private static Army Of(params CreatureStack?[] slots) => new(slots);

    private static Army Full(CreatureId creature) => new(Enumerable.Repeat<CreatureStack?>(S(creature, 5), Army.SlotCount));

    private static int Tier(CreatureId creature) => ArmyCreatures.Get(creature).Tier;

    private static readonly CreatureCatalog ArmyCreatures = CreatureCatalog.Default;

    private static readonly string[] TownRows =
    [
        "............",
        "............",
        "............",
        "............",
        "............",
        "............",
        "...A.C......",
        "............",
        "...B........",
        "............",
    ];

    private static void Set(Army army, params CreatureStack?[] slots)
    {
        for (var s = 0; s < Army.SlotCount; s++)
        {
            army.Set(s, s < slots.Length ? slots[s] : null);
        }
    }

    // The planner ----------------------------------------------------------------------------------------------

    [Fact]
    public void SplitOne_PutsOneCreatureInTheFirstFreeSlot()
    {
        var plan = ArmyArrangements.Plan(Of(S(Footman, 5), null, S(Archer, 2)), 0, ArmyArrangement.SplitOne);

        Assert.Equal([S(Footman, 4), S(Footman, 1), S(Archer, 2), null, null, null, null], plan.Army);
        Assert.Null(plan.Other);
        Assert.Contains("single creature", ArmyArrangements.Plan(Of(S(Footman, 1)), 0, ArmyArrangement.SplitOne).Refusal?.Text);
        Assert.Contains("no free slot", ArmyArrangements.Plan(Full(Footman), 0, ArmyArrangement.SplitOne).Refusal?.Text);
    }

    [Fact]
    public void Spread_SharesTheStackWithEveryFreeSlot_TheStackKeepingTheRest()
    {
        var army = Of(S(Footman, 23), S(Archer, 2));

        // 23 over six parts (the stack and five free slots): 3 each, the stack keeps 8.
        Assert.Equal([S(Footman, 8), S(Archer, 2), S(Footman, 3), S(Footman, 3), S(Footman, 3), S(Footman, 3), S(Footman, 3)],
            ArmyArrangements.Plan(army, 0, ArmyArrangement.Spread).Army);
        Assert.Equal([S(Footman, 23), S(Archer, 1), S(Archer, 1), null, null, null, null], ArmyArrangements.Plan(army, 1, ArmyArrangement.Spread).Army);
        Assert.Contains("empty", ArmyArrangements.Plan(army, 4, ArmyArrangement.Spread).Refusal?.Text);
        Assert.Contains("single creature", ArmyArrangements.Plan(Of(S(Footman, 1)), 0, ArmyArrangement.Spread).Refusal?.Text);
        Assert.Contains("no free slot", ArmyArrangements.Plan(Full(Footman), 0, ArmyArrangement.Spread).Refusal?.Text);
    }

    [Fact]
    public void Singles_FillsEveryFreeSlotWithOneCreature_AsFarAsTheStackGoes()
    {
        Assert.Equal([S(Footman, 1), S(Footman, 1), S(Footman, 1), null, S(Archer, 1), null, null],
            ArmyArrangements.Plan(Of(S(Footman, 3), null, null, null, S(Archer, 1)), 0, ArmyArrangement.Singles).Army); // the stack keeps one
        Assert.Equal([S(Footman, 15), S(Footman, 1), S(Footman, 1), S(Footman, 1), S(Footman, 1), S(Footman, 1), S(Footman, 1)],
            ArmyArrangements.Plan(Of(S(Footman, 21)), 0, ArmyArrangement.Singles).Army);
        Assert.True(ArmyArrangements.Plan(Of(S(Footman, 1)), 0, ArmyArrangement.Singles).IsRefused);
        Assert.True(ArmyArrangements.Plan(Full(Footman), 0, ArmyArrangement.Singles).IsRefused);
    }

    [Fact]
    public void Gather_TakesEveryOtherStackOfTheCreatureIntoTheClickedOne()
    {
        var plan = ArmyArrangements.Plan(Of(S(Footman, 2), S(Archer, 3), S(Footman, 4), null, S(Footman, 1)), 2, ArmyArrangement.Gather);

        Assert.Equal([null, S(Archer, 3), S(Footman, 7), null, null, null, null], plan.Army);
        Assert.Contains("no other stack", ArmyArrangements.Plan(Of(S(Footman, 2), S(Archer, 3)), 0, ArmyArrangement.Gather).Refusal?.Text);
    }

    [Fact]
    public void SendStack_GoesOntoTheSameCreatureElseTheFirstFreeSlot_AndAHerosLastStackLeavesOne()
    {
        var other = Of(S(Archer, 1), null, S(Footman, 2));

        var merged = ArmyArrangements.Plan(Of(S(Footman, 5), S(Imp, 3)), 0, ArmyArrangement.SendStack, other, armyIsHero: true);
        Assert.Equal([null, S(Imp, 3), null, null, null, null, null], merged.Army);
        Assert.Equal([S(Archer, 1), null, S(Footman, 7), null, null, null, null], merged.Other);

        var free = ArmyArrangements.Plan(Of(S(Footman, 5), S(Imp, 3)), 1, ArmyArrangement.SendStack, other, armyIsHero: true, count: 2);
        Assert.Equal([S(Footman, 5), S(Imp, 1)], free.Army.Take(2));
        Assert.Equal(S(Imp, 2), free.Other![1]);

        var last = ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.SendStack, other, armyIsHero: true);
        Assert.Equal(S(Footman, 1), last.Army[0]);
        Assert.Equal(S(Footman, 6), last.Other![2]);

        Assert.Contains("keep at least one", ArmyArrangements.Plan(Of(S(Footman, 1)), 0, ArmyArrangement.SendStack, other, armyIsHero: true).Refusal?.Text);
        Assert.Contains("keep at least one", ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.SendStack, other, armyIsHero: true, count: 5).Refusal?.Text);
        Assert.Null(ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.SendStack, other).Army[0]); // a garrison may empty
        Assert.Contains("no free slot", ArmyArrangements.Plan(Of(S(Imp, 2), S(Imp, 1)), 0, ArmyArrangement.SendStack, Full(Footman)).Refusal?.Text);
        Assert.Contains("Cannot send 6", ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.SendStack, other, count: 6).Refusal?.Text);
        Assert.Contains("no other army", ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.SendStack).Refusal?.Text);
    }

    [Fact]
    public void SendKind_SendsEveryStackOfTheCreatureAsOneStack_AHeroKeepingOneCreatureWhenItIsAllItHas()
    {
        var plan = ArmyArrangements.Plan(Of(S(Footman, 2), S(Archer, 3), S(Footman, 4)), 2, ArmyArrangement.SendKind, Of(S(Imp, 1)), armyIsHero: true);
        Assert.Equal([null, S(Archer, 3), null, null, null, null, null], plan.Army);
        Assert.Equal([S(Imp, 1), S(Footman, 6), null, null, null, null, null], plan.Other);

        var all = ArmyArrangements.Plan(Of(S(Footman, 2), null, S(Footman, 4)), 2, ArmyArrangement.SendKind, Of(S(Footman, 1)), armyIsHero: true);
        Assert.Equal([null, null, S(Footman, 1), null, null, null, null], all.Army); // one stays, in the clicked slot
        Assert.Equal(S(Footman, 6), all.Other![0]);

        Assert.True(ArmyArrangements.Plan(Of(S(Footman, 1)), 0, ArmyArrangement.SendKind, Of(), armyIsHero: true).IsRefused);
        Assert.True(ArmyArrangements.Plan(Of(S(Imp, 1)), 0, ArmyArrangement.SendKind, Full(Footman)).IsRefused);
    }

    [Fact]
    public void GiveAll_MovesWhatFits_MergingLikeCreatures_AndAHeroKeepsOneCreatureOfItsWeakestStack()
    {
        var army = Of(S(Devil, 2), S(Imp, 10), S(Footman, 3));

        var plan = ArmyArrangements.Plan(army, 0, ArmyArrangement.GiveAll, Of(S(Imp, 5)), armyIsHero: true, tier: Tier);
        Assert.Equal([null, null, S(Footman, 1), null, null, null, null], plan.Army); // footmen and imps are tier 1; the footmen are fewer
        Assert.Equal([S(Imp, 15), S(Devil, 2), S(Footman, 2), null, null, null, null], plan.Other);
        Assert.Empty(plan.Stayed);

        var garrison = ArmyArrangements.Plan(army, 0, ArmyArrangement.GiveAll, Of(), tier: Tier);
        Assert.Equal(Of().Slots, garrison.Army); // a garrison gives everything

        // Six slots taken in the other army: the devils take the last, the archers merge, the footmen stay, so nothing else need stay.
        var crowded = Of(S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1));
        var partial = ArmyArrangements.Plan(Of(S(Devil, 2), S(Footman, 3), S(Archer, 4)), 0, ArmyArrangement.GiveAll, crowded, armyIsHero: true, tier: Tier);
        Assert.Equal([null, S(Footman, 3), null, null, null, null, null], partial.Army);
        Assert.Equal([S(Footman, 3)], partial.Stayed);
        Assert.Equal(S(Archer, 5), partial.Other![0]);
        Assert.Equal(S(Devil, 2), partial.Other[6]);

        Assert.Contains("keep at least one", ArmyArrangements.Plan(Of(S(Imp, 1)), 0, ArmyArrangement.GiveAll, Of(), armyIsHero: true, tier: Tier).Refusal?.Text);
        Assert.Contains("no free slot", ArmyArrangements.Plan(Of(S(Imp, 1)), 0, ArmyArrangement.GiveAll, Full(Footman), tier: Tier).Refusal?.Text);
        Assert.Contains("no army", ArmyArrangements.Plan(Of(), 0, ArmyArrangement.GiveAll, Of(S(Imp, 1)), tier: Tier).Refusal?.Text);
    }

    [Fact]
    public void GiveAll_LeavesTheFewestOfTheLowestTier()
    {
        var plan = ArmyArrangements.Plan(Of(S(Footman, 9), S(Imp, 4), S(Devil, 1)), 0, ArmyArrangement.GiveAll, Of(), armyIsHero: true, tier: Tier);

        Assert.Equal([null, S(Imp, 1), null, null, null, null, null], plan.Army);
        Assert.Equal([S(Footman, 9), S(Imp, 3), S(Devil, 1), null, null, null, null], plan.Other);
    }

    [Fact]
    public void Swap_TradesTheArmiesSlotForSlot_NeverLeavingAHeroEmpty()
    {
        var plan = ArmyArrangements.Plan(Of(S(Footman, 2)), 0, ArmyArrangement.Swap, Of(null, S(Imp, 3)), armyIsHero: true, otherIsHero: true);

        Assert.Equal(Of(null, S(Imp, 3)).Slots, plan.Army);
        Assert.Equal(Of(S(Footman, 2)).Slots, plan.Other);
        Assert.Contains("keep at least one", ArmyArrangements.Plan(Of(S(Footman, 2)), 0, ArmyArrangement.Swap, Of(), armyIsHero: true).Refusal?.Text);
        Assert.False(ArmyArrangements.Plan(Of(S(Footman, 2)), 0, ArmyArrangement.Swap, Of()).IsRefused); // a garrison may end empty
        Assert.Contains("Both armies are empty", ArmyArrangements.Plan(Of(), 0, ArmyArrangement.Swap, Of()).Refusal?.Text);
    }

    [Fact]
    public void SwappingTwoArmiesTheSameSlotForSlot_IsRefused_AndNotLogged()
    {
        var state = Create("AC.B");
        Set(state.GetHero(A).Army, S(Footman, 3), null, S(Imp, 4));
        Set(state.GetHero(C).Army, S(Footman, 3), null, S(Imp, 4));
        var session = Start(state);
        session.Step(A, Direction.East);
        var logged = session.CommandLog.Count;

        var result = session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Swap, ArmyRef.OfHero(C)));

        Assert.Contains("the same", result.Error);
        Assert.Equal(logged, session.CommandLog.Count);
    }

    [Fact]
    public void OnlySendingAStack_TakesACount()
    {
        Assert.Contains("number of creatures", ArmyArrangements.Plan(Of(S(Footman, 5)), 0, ArmyArrangement.Spread, count: 2).Refusal?.Text);
    }

    // The command ----------------------------------------------------------------------------------------------

    [Fact]
    public void WithinAHero_TheArrangementIsOneCommand_AnytimeOnItsTurn()
    {
        var state = Create("A..B");
        var hero = state.GetHero(A);
        Set(hero.Army, S(Footman, 7), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1));
        var session = Start(state);
        var changed = new List<ArmyChanged>();
        session.Events.Subscribe<ArmyChanged>(changed.Add);

        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Spread)).ThrowIfRejected();
        Assert.Equal([3, 2, 2], new[] { 0, 5, 6 }.Select(s => hero.Army[s]!.Count));
        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 1, ArmyArrangement.Gather)).ThrowIfRejected();
        Assert.Equal(S(Archer, 4), hero.Army[1]);
        Assert.Equal(2, changed.Count);

        var refused = session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 3, ArmyArrangement.SplitOne));
        Assert.Contains("empty", refused.Error);
        Assert.False(session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(B), 0, ArmyArrangement.Spread)).IsAccepted); // Red's hero
        Assert.False(session.Execute(new ArrangeArmyCommand(Red, ArmyRef.OfHero(B), 0, ArmyArrangement.Spread)).IsAccepted); // not Red's turn
        Assert.Equal(2, changed.Count);
    }

    [Fact]
    public void BetweenHeroes_OnlyWhileTheirExchangeIsOpen_AndTheOutcomeListsWhatStayed()
    {
        var state = Create("AC.B");
        var a = state.GetHero(A);
        var c = state.GetHero(C);
        Set(a.Army, S(Footman, 3), S(Imp, 4), S(Devil, 1));
        Set(c.Army, S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1));
        var session = Start(state);
        var give = new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.GiveAll, ArmyRef.OfHero(C));

        Assert.Contains("exchange is open", session.Execute(give).Error);
        session.Step(A, Direction.East);
        Assert.IsType<HeroExchangeDecision>(state.PendingDecision);

        var result = session.Execute(give);
        result.ThrowIfRejected();
        Assert.Equal([S(Imp, 4), S(Devil, 1)], Assert.IsAssignableFrom<IReadOnlyList<CreatureStack>>(result.Outcome)); // one free slot: the footmen took it
        Assert.Equal(S(Footman, 3), c.Army[6]);
        Assert.Equal(Of(null, S(Imp, 4), S(Devil, 1)).Slots, a.Army.Slots);

        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(C), 0, ArmyArrangement.Swap, ArmyRef.OfHero(A))).ThrowIfRejected();
        Assert.Equal(S(Imp, 4), c.Army[1]);
        Assert.Equal(S(Footman, 3), a.Army[6]);
        Assert.False(session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.SendStack)).IsAccepted); // no receiver named
    }

    [Fact]
    public void InATown_StacksMoveBetweenTheGarrisonAndTheVisitingHero_WhoKeepsAStack()
    {
        var state = Create(TownRows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var hero = state.GetHero(A);
        hero.Position = town.VisitPosition;
        Set(hero.Army, S(Footman, 6));
        town.Garrison.Set(3, S(Footman, 2));
        town.Garrison.Set(4, S(Archer, 5));
        var session = Start(state);
        var visitor = ArmyRef.OfTown(town.Id, TownArmy.VisitingHero);
        var garrison = ArmyRef.OfTown(town.Id, TownArmy.Garrison);

        session.Execute(new ArrangeArmyCommand(Blue, visitor, 0, ArmyArrangement.SendKind, garrison)).ThrowIfRejected();
        Assert.Equal(S(Footman, 1), hero.Army[0]); // the hero's only stack leaves one
        Assert.Equal(S(Footman, 7), town.Garrison[3]);

        session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.GiveAll, visitor)).ThrowIfRejected();
        Assert.True(town.Garrison.IsEmpty); // the garrison gives everything
        Assert.Equal(Of(S(Footman, 8), S(Archer, 5)).Slots, hero.Army.Slots);

        Assert.Contains("empty", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.Singles)).Error);
    }

    [Fact]
    public void ATownsArmies_RefuseAStrangerOrAMixedPair()
    {
        var state = Create(TownRows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.Garrison.Set(0, S(Footman, 4));
        state.GetHero(A).Position = new MapPosition(10, 9); // away from the entrance: no visitor
        var session = Start(state);
        var garrison = ArmyRef.OfTown(town.Id, TownArmy.Garrison);

        Assert.Contains("visiting", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack, ArmyRef.OfTown(town.Id, TownArmy.VisitingHero))).Error);
        Assert.Contains("garrison and its visiting hero", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack, ArmyRef.OfHero(A))).Error);
        Assert.Contains("garrison and its visiting hero", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack, garrison)).Error);
        Assert.Contains("either a hero", session.Execute(new ArrangeArmyCommand(Blue, new ArmyRef(), 0, ArmyArrangement.Spread)).Error);
        Assert.Equal(S(Footman, 4), town.Garrison[0]);
    }

    [Fact]
    public void ARefusedArrangement_ChangesNothing_AndPublishesNothing()
    {
        var state = Create("AC.B");
        var a = state.GetHero(A);
        var c = state.GetHero(C);
        Set(a.Army, S(Imp, 2));
        Set(c.Army, S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1));
        var session = Start(state);
        session.Step(A, Direction.East);
        var changed = new List<ArmyChanged>();
        session.Events.Subscribe<ArmyChanged>(changed.Add);
        var (beforeA, beforeC) = (a.Army.Slots.ToList(), c.Army.Slots.ToList());

        Assert.Contains("no free slot", session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.GiveAll, ArmyRef.OfHero(C))).Error);
        Assert.Contains("no free slot", session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.SendStack, ArmyRef.OfHero(C))).Error);

        Assert.Equal(beforeA, a.Army.Slots);
        Assert.Equal(beforeC, c.Army.Slots);
        Assert.Empty(changed);
    }

    [Fact]
    public void BetweenArmies_BothAreWrittenBeforeEitherIsAnnounced()
    {
        var state = Create("AC.B");
        var a = state.GetHero(A);
        var c = state.GetHero(C);
        Set(a.Army, S(Footman, 5), S(Imp, 3));
        Set(c.Army, S(Archer, 2));
        var session = Start(state);
        session.Step(A, Direction.East);
        int Total() => a.Army.Stacks.Concat(c.Army.Stacks).Sum(s => s.Stack.Count);
        var total = Total();
        var seen = new List<int>();
        session.Events.Subscribe<ArmyChanged>(_ => seen.Add(Total()));

        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.SendStack, ArmyRef.OfHero(C), 4)).ThrowIfRejected();

        Assert.Equal([total, total], seen);
        Assert.Equal(S(Footman, 1), a.Army[0]); // a chosen number: four of five
        Assert.Equal(S(Footman, 4), c.Army[1]);
    }

    [Fact]
    public void ThePreview_ShowsWhatTheCommandWouldDoAndLeave_WithoutChangingAnything()
    {
        var state = Create("AC.B");
        var a = state.GetHero(A);
        var c = state.GetHero(C);
        Set(a.Army, S(Footman, 3), S(Imp, 4), S(Devil, 1));
        Set(c.Army, S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1), S(Archer, 1));
        var session = Start(state);
        var (army, other) = (ArmyRef.OfHero(A), ArmyRef.OfHero(C));
        Assert.Contains("exchange is open", ArmyArrangementPreview.Of(state, Blue, army, 0, ArmyArrangement.GiveAll, other).Refusal?.Text);
        session.Step(A, Direction.East);
        var changed = new List<ArmyChanged>();
        session.Events.Subscribe<ArmyChanged>(changed.Add);
        var digest = GameStateDigest.Describe(state);

        var preview = ArmyArrangementPreview.Of(state, Blue, army, 0, ArmyArrangement.GiveAll, other);

        Assert.Null(preview.Refusal);
        Assert.Equal([S(Imp, 4), S(Devil, 1)], preview.Stayed);
        Assert.Equal("Two stacks stayed: no free slot.", preview.StayedNote?.Text);
        Assert.Equal(digest, GameStateDigest.Describe(state));
        Assert.Empty(changed);

        var result = session.Execute(new ArrangeArmyCommand(Blue, army, 0, ArmyArrangement.GiveAll, other));
        Assert.Equal(preview.Stayed, Assert.IsAssignableFrom<IReadOnlyList<CreatureStack>>(result.Outcome));
        Assert.Equal(preview.Army, a.Army.Slots);
        Assert.Equal(preview.Other, c.Army.Slots);
    }

    [Fact]
    public void ThePreview_RefusesAsTheCommandDoes()
    {
        var state = Create(TownRows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.Garrison.Set(0, S(Footman, 4));
        Set(state.GetHero(A).Army, S(Footman, 1));
        state.GetHero(A).Position = new MapPosition(10, 9); // no visitor
        var session = Start(state);
        var garrison = ArmyRef.OfTown(town.Id, TownArmy.Garrison);
        var commands = new[]
        {
            new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack, ArmyRef.OfTown(town.Id, TownArmy.VisitingHero)),
            new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack, ArmyRef.OfHero(A)),
            new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.SendStack),
            new ArrangeArmyCommand(Blue, garrison, 5, ArmyArrangement.Spread),
            new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Spread),
            new ArrangeArmyCommand(Blue, ArmyRef.OfHero(B), 0, ArmyArrangement.Spread),
            new ArrangeArmyCommand(Blue, new ArmyRef(), 0, ArmyArrangement.Spread),
        };

        foreach (var command in commands)
        {
            var refusal = ArmyArrangementPreview.Of(state, Blue, command.Army, command.Slot, command.Arrangement, command.Other, command.Count).Refusal;
            Assert.NotNull(refusal);
            Assert.Equal(session.Execute(command).Error, refusal?.Text);
        }

        state.PendingDecision = new TreasureChestDecision(A, new MapObjectId(999), 1000, 500);
        Assert.Equal("Resolve the pending decision first.", ArmyArrangementPreview.Of(state, Blue, garrison, 0, ArmyArrangement.Spread).Refusal?.Text);
    }

    /// <summary>
    /// Every arrangement on every army, slot, receiver and count, in each situation (no question, two heroes' exchange, a town's exchange, another
    /// question, a town with its garrison and visitor): the preview refuses exactly what the command refuses, with its words, and a refusal
    /// changes nothing; otherwise the preview shows the armies the command leaves. A hero with one stack meets the keep-one-stack rule.
    /// </summary>
    [Theory]
    [InlineData("map")]
    [InlineData("town")]
    [InlineData("exchange")]
    [InlineData("town exchange")]
    [InlineData("question")]
    public void ThePreview_AgreesWithTheCommand_InEverySituation(string situation)
    {
        var (session, refs) = Situation(situation);
        var (cases, accepted) = (0, 0);
        foreach (var army in refs)
        {
            foreach (var arrangement in Enum.GetValues<ArmyArrangement>())
            {
                foreach (var slot in new[] { 0, 2, 7 })
                {
                    foreach (var other in refs.Prepend(null))
                    {
                        foreach (var count in new int?[] { null, 2 })
                        {
                            var state = session.State;
                            var preview = ArmyArrangementPreview.Of(state, Blue, army, slot, arrangement, other, count);
                            var before = refs.Select(r => ArmyOf(state, r)?.Slots.ToList()).ToList();
                            var result = session.Execute(new ArrangeArmyCommand(Blue, army, slot, arrangement, other, count));
                            var what = $"{situation}: {arrangement} of {army} slot {slot} to {other?.ToString() ?? "none"} count {count}";
                            Assert.True(preview.Refusal?.Text == result.Error, $"{what}: the preview says '{preview.Refusal}', the command '{result.Error}'");
                            if (result.IsAccepted)
                            {
                                Assert.Equal(preview.Army, ArmyOf(state, army)!.Slots);
                                if (other is not null && preview.Other is not null)
                                {
                                    Assert.Equal(preview.Other, ArmyOf(state, other)!.Slots);
                                }

                                Assert.Equal(preview.Stayed, Assert.IsAssignableFrom<IReadOnlyList<CreatureStack>>(result.Outcome));
                                (session, refs) = Situation(situation); // a fresh game for the next case
                                accepted++;
                            }
                            else
                            {
                                Assert.Equal(before, refs.Select(r => ArmyOf(state, r)?.Slots.ToList()).ToList());
                            }

                            cases++;
                        }
                    }
                }
            }
        }

        Assert.True(cases > 500);
        Assert.True(situation == "question" ? accepted == 0 : accepted > 20, $"{situation}: {accepted} accepted of {cases}");
    }

    /// <summary>A started game in <paramref name="situation"/>, and the armies named in it (the last a garrison hero's own, which the core does not know).</summary>
    private static (GameSession Session, ArmyRef[] Refs) Situation(string situation)
    {
        if (situation is "map" or "exchange")
        {
            var state = Create("AC.B");
            Set(state.GetHero(A).Army, S(Footman, 3), S(Imp, 4), S(Devil, 1), S(Imp, 1));
            Set(state.GetHero(C).Army, null, null, S(Imp, 3)); // one stack: it keeps a creature
            var session = Start(state);
            if (situation == "exchange")
            {
                session.Step(A, Direction.East);
                Assert.IsType<HeroExchangeDecision>(state.PendingDecision);
            }

            return (session, [ArmyRef.OfHero(A), ArmyRef.OfHero(C), ArmyRef.OfHero(B)]);
        }

        var town = Create(TownRows);
        var haven = AddTown(town, TownIds.Haven, 0, 0, Blue);
        var visitor = town.GetHero(C);
        visitor.Position = haven.VisitPosition;
        Set(visitor.Army, S(Archer, 6), S(Imp, 2));
        Set(haven.Garrison, S(Footman, 8), null, S(Archer, 1));
        var inside = town.GetHero(A);
        if (situation == "town")
        {
            Set(visitor.Army, null, S(Imp, 5)); // one stack: it keeps a creature
        }

        if (situation == "town exchange")
        {
            inside.Army.Set(0, null);
            town.RemoveHero(inside);
            haven.GarrisonHero = inside;
        }
        else
        {
            inside.Position = new MapPosition(10, 9);
        }

        var game = Start(town);
        if (situation == "town exchange")
        {
            game.Execute(new OpenTownExchangeCommand(Blue, haven.Id)).ThrowIfRejected();
        }
        else if (situation == "question")
        {
            town.PendingDecision = new TreasureChestDecision(C, new MapObjectId(999), 1000, 500);
        }

        return (game, [ArmyRef.OfTown(haven.Id, TownArmy.Garrison), ArmyRef.OfTown(haven.Id, TownArmy.VisitingHero), ArmyRef.OfHero(C), ArmyRef.OfHero(A)]);
    }

    /// <summary>The army <paramref name="army"/> names now.</summary>
    private static Army? ArmyOf(GameState state, ArmyRef army) =>
        army.Hero is { } hero ? state.FindHero(hero)?.Army
        : state.FindObject(army.Town!.Value) is Town town ? army.Which == TownArmy.Garrison ? town.Garrison : TownRules.VisitingHero(state, town)?.Army
        : null;

    [Fact]
    public void TheStayedNote_CountsTheStacksInWords()
    {
        Assert.Null(new ArrangedArmies([], null, []).StayedNote);
        Assert.Equal("One stack stayed: no free slot.", new ArrangedArmies([], null, [S(Imp, 1)]).StayedNote?.Text);
        Assert.Equal("Three stacks stayed: no free slot.", new ArrangedArmies([], null, [S(Imp, 1), S(Imp, 2), S(Devil, 1)]).StayedNote?.Text);
    }

    [Fact]
    public void WhileAQuestionWaits_OnlyTheExchangeLetsAHerosStacksMove_AndATownWaits()
    {
        var state = Create(TownRows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.Garrison.Set(0, S(Footman, 4));
        Set(state.GetHero(A).Army, S(Footman, 6));
        var session = Start(state);
        var garrison = ArmyRef.OfTown(town.Id, TownArmy.Garrison);

        state.PendingDecision = new TreasureChestDecision(A, new MapObjectId(999), 1000, 500);
        Assert.Contains("pending decision", session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Spread)).Error);
        Assert.Contains("pending decision", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.Spread)).Error);

        state.PendingDecision = new HeroExchangeDecision(A, C);
        session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Spread)).ThrowIfRejected();
        Assert.Contains("pending decision", session.Execute(new ArrangeArmyCommand(Blue, garrison, 0, ArmyArrangement.Spread)).Error);
        Assert.Equal(S(Footman, 4), town.Garrison[0]);

        // A hero outside the open exchange waits with the rest of the map: no arrangement, no stack moved.
        state.PendingDecision = new HeroExchangeDecision(C, new HeroId(99));
        var before = state.GetHero(A).Army.Slots.ToList();
        Assert.Contains("pending decision", session.Execute(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.SplitOne)).Error);
        Assert.Contains("pending decision", session.Execute(new MoveStackCommand(Blue, A, 0, A, 6, 1)).Error);
        Assert.Equal(before, state.GetHero(A).Army.Slots);
    }

    [Fact]
    public void TheNewCommands_RoundTripThroughRecordsAndLanMessages()
    {
        var options = EternalWars.Core.Data.Records.GameRecordSerializer.CreateOptions();
        GameCommand[] commands =
        [
            new ArrangeArmyCommand(Blue, ArmyRef.OfTown(new MapObjectId(4), TownArmy.VisitingHero), 2, ArmyArrangement.SendStack, ArmyRef.OfHero(A), 3),
            new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.Singles),
            new TransferArtifactsCommand(Blue, A, C, EternalWars.Core.Domain.Artifacts.ArtifactTransfer.SwapWorn),
            new UnequipAllCommand(Blue, A),
            new GiveWarMachinesCommand(Blue, C, A),
        ];

        foreach (var command in commands)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(command, options);
            Assert.Equal(command, System.Text.Json.JsonSerializer.Deserialize<GameCommand>(json, options));
        }
    }
}
