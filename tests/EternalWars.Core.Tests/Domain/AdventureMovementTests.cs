using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Click-to-move and object visits, end to end through <c>GameSession</c>.</summary>
public class AdventureMovementTests
{
    [Theory]
    [InlineData(50, 70)]
    [InlineData(65, 92)]
    [InlineData(75, 106)]
    [InlineData(100, 141)]
    [InlineData(125, 176)]
    [InlineData(150, 212)]
    [InlineData(175, 247)]
    [InlineData(200, 282)]
    [InlineData(250, 352)]
    public void DiagonalCostsKeepTheOriginalRounding(int straight, int diagonal) =>
        Assert.Equal(diagonal, MovementRules.DiagonalCost(straight));

    [Fact]
    public void MoveTo_PublishesOneHeroMovedPerStep()
    {
        var session = Start(Create("A....", "....B"));
        var steps = new List<HeroMoved>();
        session.Events.Subscribe<HeroMoved>(steps.Add);

        var outcome = session.MoveTo(A, new MapPosition(3, 0));

        Assert.Equal(new MovementOutcome(3, MoveResult.Moved, Arrived: true), outcome);
        Assert.Equal([1, 2, 3], steps.Select(s => s.To.X));
    }

    [Fact]
    public void MoveTo_StopsAtDayBoundaryAndContinuesNextTurn()
    {
        var session = Start(Create("A...................", "B..................."));
        var target = new MapPosition(19, 0);

        var first = session.MoveTo(A, target);
        session.EndTurn();
        session.EndTurn();
        var second = session.MoveTo(A, target);

        Assert.Equal(new MovementOutcome(15, MoveResult.NotEnoughMovementPoints, Arrived: false), first);
        Assert.Equal(new MovementOutcome(4, MoveResult.Moved, Arrived: true), second);
    }

    [Fact]
    public void MoveTo_UnreachableTarget_ReportsNoPath()
    {
        var session = Start(Create("A~.", "B~."));

        Assert.Equal(MoveResult.NoPath, session.MoveTo(A, new MapPosition(2, 0)).StopReason);
    }

    [Fact]
    public void AdjacentInteraction_IsARepeatableTarget_ButNeverAPassageOrLanding()
    {
        var state = Create("A...B");
        var definition = MapObjectCatalog.Default.Get(BuiltInMapObjects.Sign) with { Footprint = new Footprint([".A"]) };
        var sign = new SignPost(state.NextObjectId(), definition, new MapPosition(1, 0), "Keep out");
        state.AddObject(sign);
        var session = Start(state);
        var hero = state.GetHero(A);
        var before = hero.MovementPoints;
        var visits = new List<SignRead>();
        session.Events.Subscribe<SignRead>(visits.Add);
        var at = sign.VisitPosition;
        Assert.Equal(new MapPosition(2, 0), at);
        Assert.Equal(FootprintCell.Adjacent, state.ObjectCellAt(at)?.Cell);
        Assert.Equal(MoveResult.Blocked, MovementRules.CheckTile(state, at));
        Assert.False(RouteRules.Passable(state, hero, at, RouteView.Owner));
        Assert.False(MapConnectivity.OpenAfterClearing(state, at));
        Assert.Equal(200, new PathFinder(state).CostsFrom(A).CostTo(at));
        Assert.Null(new PathFinder(state).FindPath(A, new MapPosition(3, 0)));

        Assert.False(session.MoveTo(A, at).Arrived);
        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(before - 200, hero.MovementPoints);
        Assert.Single(visits);
        Assert.Same(sign, state.FindObject(sign.Id));
        session.Step(A, Direction.East);
        Assert.Equal(2, visits.Count);
        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(before - 300, hero.MovementPoints);
        Assert.Equal(MoveResult.Blocked, MovementRules.CheckTile(state, at));
    }

    [Fact]
    public void InteractionCells_AreExclusive_AndTheCatalogDistinguishesThemFromRemoval()
    {
        Assert.Throws<FormatException>(() => new Footprint(["VA"]));
        Assert.Throws<FormatException>(() => new Footprint(["AA"]));
        Assert.Throws<FormatException>(() => Footprint.Obstacle(["BA"]));
        var adjacent = new Footprint(["B.", ".A"]);
        Assert.True(adjacent.HasVisit);
        Assert.True(adjacent.IsAdjacent);
        Assert.Equal((1, 1), adjacent.VisitOffset);
        Assert.Equal(2, adjacent.OccupiedCells.Count);
        Assert.False(Footprint.Single.IsAdjacent);
        Assert.All(BuiltInMapObjects.All.Where(d => d.IsPickup), d => Assert.True(d.Footprint.IsAdjacent));
        foreach (var id in new[] { BuiltInMapObjects.Prison, BuiltInMapObjects.QuestGuard,
            BuiltInMapObjects.ColouredId(BuiltInMapObjects.BorderGuard, ObjectColour.Green) })
        {
            var definition = MapObjectCatalog.Default.Get(id);
            Assert.True(definition.Footprint.IsAdjacent);
            Assert.False(BuiltInMapObjects.Legacy(definition).Footprint.IsAdjacent);
        }
    }

    [Fact]
    public void VisitingResourcePile_GrantsResourcesAndRemovesPile()
    {
        var state = Create("A..", "..B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Lumber), 2, 0);
        var session = Start(state);
        var events = new List<IEvent>();
        session.Events.Subscribe<IEvent>(events.Add);

        var amount = pile.Amount!.Value; // rolled at the start
        Assert.Equal(MoveResult.Blocked, MovementRules.CheckTile(state, pile.VisitPosition));
        Assert.True(MapConnectivity.OpenAfterClearing(state, pile.VisitPosition));
        Assert.NotNull(session.RoutePlans.Plan(Blue, A, pile.VisitPosition));
        var hero = state.GetHero(A);
        var before = hero.MovementPoints;
        var outcome = session.MoveTo(A, pile.VisitPosition);

        Assert.Equal(new MovementOutcome(1, MoveResult.CollectedFromAdjacent, Arrived: false), outcome);
        Assert.Null(session.RoutePlans.Destination(Blue, A));
        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(before - 200, hero.MovementPoints);
        Assert.Single(events.OfType<HeroMoved>());
        Assert.Contains(new HeroMovementGained(A, -100, before - 200), events);
        Assert.Equal(amount, session.State.GetPlayer(Blue).Resources.Lumber);
        Assert.Empty(session.State.Objects);
        Assert.Contains(new ResourcePileCollected(A, pile.Id, ResourceType.Lumber, amount), events);
        Assert.Contains(new MapObjectRemoved(pile.Id), events);

        Assert.Equal(MoveResult.Moved, MovementRules.CheckTile(state, pile.VisitPosition));
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.East));
        Assert.Equal(pile.VisitPosition, hero.Position);
        Assert.Equal(before - 300, hero.MovementPoints);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(200, 59)]
    public void AdjacentPickup_ChargesTheDiagonalStep_OnlyWithMovementLeft(int before, int after)
    {
        var state = Create("A...", "....", "...B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Lumber), 2, 1);
        // The first step leaves 1,400 points. A map event spends the rest down to the test budget.
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [new MapEventDefinition("toll", MapEventKind.Hero, [new MovementAction(new NumberExpr(before - 1400))])],
            Cells = [new EventCell(1, 0, 0, "toll")],
        });
        var session = Start(state);
        var hero = state.GetHero(A);
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.East));
        Assert.Equal(before, hero.MovementPoints);
        var events = new List<IEvent>();
        session.Events.Subscribe<IEvent>(events.Add);

        var result = session.MoveTo(A, pile.VisitPosition);

        Assert.Equal(before == 0 ? MoveResult.NotEnoughMovementPoints : MoveResult.CollectedFromAdjacent, result.StopReason);
        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(after, hero.MovementPoints);
        Assert.Equal(before == 0, state.FindObject(pile.Id) is not null);
        Assert.Empty(events.OfType<HeroMoved>());
        Assert.Equal(after - before, events.OfType<HeroMovementGained>().Sum(e => e.Amount));
    }

    [Fact]
    public void Prospecting_SometimesGivesHalfAgainFromAPile_AndNeverMore()
    {
        var amounts = new HashSet<int>();
        for (var i = 1; i <= 40; i++)
        {
            var state = Create(new GameOptions(Seed: (ulong)i), "A..", "..B");
            state.GetHero(A).Skills.Set(BuiltInSkills.Prospecting, SkillLevel.Expert);
            var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Lumber), 2, 0);
            pile.Amount = 7;
            var session = Start(state);
            var events = new List<IEvent>();
            session.Events.Subscribe<IEvent>(events.Add);

            session.MoveTo(A, pile.VisitPosition);

            amounts.Add(events.OfType<ResourcePileCollected>().Single().Amount);
        }

        Assert.Equal([7, 11], amounts.Order()); // 7 plus half rounded up; 30 % chance, 40 seeds
    }

    [Fact]
    public void CapturedMine_ProducesIncomeOnOwnersNextTurn()
    {
        var state = Create(
            "......",
            "......",
            "A....B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 1, 0);
        var session = Start(state);
        ObjectOwnerChanged? captured = null;
        session.Events.Subscribe<ObjectOwnerChanged>(e => captured = e);

        session.MoveTo(A, mine.VisitPosition);
        session.EndTurn();
        session.EndTurn();

        Assert.Equal(new ObjectOwnerChanged(mine.Id, MapObjectKind.Mine, null, Blue), captured);
        Assert.Equal(1000, session.State.GetPlayer(Blue).Resources.Gold); // no base income, only the mine
    }

    [Theory]
    [InlineData(TreasureChestReward.Gold, 1500, 0)]
    [InlineData(TreasureChestReward.Experience, 0, 1000)]
    public void TreasureChest_AsksForChoiceAndBlocksUntilResolved(TreasureChestReward reward, int expectedGold, int expectedExperience)
    {
        var state = Create("A...", "...B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 2, 0);
        chest.FixedValues = new ChestValues(1500, 1000);
        var session = Start(state);

        var hero = state.GetHero(A);
        var before = hero.MovementPoints;
        var outcome = session.MoveTo(A, chest.VisitPosition);

        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(before - 200, hero.MovementPoints);
        Assert.Equal(MoveResult.DecisionPending, outcome.StopReason);
        Assert.IsType<TreasureChestDecision>(session.State.PendingDecision);
        Assert.Equal(MoveResult.DecisionPending, session.Step(A, Direction.East));
        Assert.Throws<InvalidOperationException>(session.EndTurn);

        session.ResolveChest(reward);

        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(before - 200, hero.MovementPoints);
        // 1000 experience is level 2: a level-up choice follows the chest.
        Assert.Equal(reward == TreasureChestReward.Experience ? typeof(LevelUpDecision) : null, session.State.PendingDecision?.GetType());
        Assert.Empty(session.State.Objects);
        Assert.Equal(expectedGold, session.State.GetPlayer(Blue).Resources.Gold);
        Assert.Equal(expectedExperience, session.State.GetHero(A).Experience);
    }

    [Fact]
    public void Gate_TeleportsHeroToLinkedGateAndPathContinues()
    {
        var state = CreateLevels(
            ["A....", ".....", "....B"],
            [".....", ".....", "....."]);
        var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 2, 0);
        var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 0, 0, 1);
        Link(surface, underground);
        var session = Start(state);
        HeroTeleported? teleported = null;
        session.Events.Subscribe<HeroTeleported>(e => teleported = e);

        var outcome = session.MoveTo(A, new MapPosition(4, 2, 1));

        Assert.True(outcome.Arrived);
        Assert.Equal(new HeroTeleported(A, surface.VisitPosition, underground.VisitPosition), teleported);
        Assert.Equal(new MapPosition(4, 2, 1), session.State.GetHero(A).Position);
    }

    [Fact]
    public void Gate_WithOccupiedExit_DoesNotTeleport()
    {
        var state = CreateLevels(
            ["A....", ".....", "....."],
            [".....", ".....", "....."]);
        var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 2, 0);
        var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 0, 0, 1);
        Link(surface, underground);
        state.GetHero(A).Position = new MapPosition(2, 2);
        var session = Start(state);
        state.AddHero(new Hero(B, "Bravo", Red, underground.VisitPosition));

        session.Step(A, Direction.NorthEast);

        Assert.Equal(surface.VisitPosition, session.State.GetHero(A).Position);
    }
}
