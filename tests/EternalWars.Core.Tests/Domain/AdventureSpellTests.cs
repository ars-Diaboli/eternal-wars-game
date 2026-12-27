using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Adventure spells (ADR-071, ADR-073, ADR-120): mana and 500 movement points; Town Portal, Dimension Door, View Terrain, Pathfinder's Call, Ashwalk.</summary>
public class AdventureSpellTests
{
    private static Hero Mage(GameState state, params string[] spells)
    {
        var hero = state.GetHero(A);
        hero.HasSpellBook = true;
        hero.Knowledge = 10;
        foreach (var spell in spells)
        {
            hero.Learn(spell);
        }

        return hero;
    }

    private static CommandResult Cast(GameSession session, string spell, MapPosition? target = null) =>
        session.Execute(new CastAdventureSpellCommand(Blue, A, spell, target));

    [Fact]
    public void ACast_CostsItsMana_And500MovementPoints_AndNeedsBoth()
    {
        var state = Create("A.........................", "........................B.");
        var hero = Mage(state, AdventureMagic.ViewTerrain);
        var session = Start(state);
        var (mana, movement) = (hero.Mana, hero.MovementPoints);

        Assert.True(Cast(session, AdventureMagic.ViewTerrain).IsAccepted);
        Assert.Equal((mana - AdventureMagic.Cost(state, hero, AdventureMagic.ViewTerrain), movement - AdventureMagic.MovementCost), (hero.Mana, hero.MovementPoints));

        hero.MovementPoints = AdventureMagic.MovementCost - 1;
        Assert.Contains("500 movement points", Cast(session, AdventureMagic.ViewTerrain).Error);
        hero.MovementPoints = 2000;
        hero.Mana = 0;
        Assert.Contains("mana", Cast(session, AdventureMagic.ViewTerrain).Error);
        hero.Mana = 50;
        Assert.False(Cast(session, AdventureMagic.TownPortal).IsAccepted); // not in its book
        hero.HasSpellBook = false;
        Assert.Contains("spell book", Cast(session, AdventureMagic.ViewTerrain).Error);
        Assert.Contains("cannot be cast on the map", AdventureMagic.Refusal(state, Mage(state, "light.bless"), "light.bless", null)?.Text);
    }

    [Fact]
    public void TownPortal_TakesTheHeroToTheNearestOwnTownWithAFreeEntrance()
    {
        var state = Create(Enumerable.Repeat("..............................", 10).Append("...........................A..").Append("............................B.").ToArray());
        var near = AddTown(state, TownIds.Haven, 20, 0, Blue);
        AddTown(state, TownIds.Haven, 0, 0, Blue);
        Mage(state, AdventureMagic.TownPortal);
        var session = Start(state);

        Assert.True(Cast(session, AdventureMagic.TownPortal).IsAccepted);
        Assert.Equal(near.VisitPosition, state.GetHero(A).Position);
    }

    [Theory]
    [InlineData(6, 0, true)]
    [InlineData(4, 4, true)]
    [InlineData(7, 0, false)] // too far
    [InlineData(2, 1, false)] // not a straight line
    public void DimensionDoor_GoesUpToSixTilesInAStraightLine(int dx, int dy, bool goes)
    {
        var state = Create(new[] { "A............." }.Concat(Enumerable.Repeat("..............", 9)).Append(".............B").ToArray());
        var hero = Mage(state, AdventureMagic.DimensionDoor);
        var session = Start(state);
        var to = new MapPosition(hero.Position.X + dx, hero.Position.Y + dy);

        Assert.Equal(goes, Cast(session, AdventureMagic.DimensionDoor, to).IsAccepted);
        Assert.Equal(goes ? to : new MapPosition(0, 0), hero.Position);
    }

    [Fact]
    public void RoutePlans_RefreshDayMarkersWhenWalkingRunsOutOfMovement()
    {
        var session = Start(Create("A........................................B"));
        var plans = session.RoutePlans;
        var target = new MapPosition(40, 0);
        Assert.NotNull(plans.Plan(Blue, A, target));
        Assert.False(session.MoveTo(A, target).Arrived);
        var tomorrow = Assert.IsType<HeroPath>(plans.Remaining(Blue, A));
        Assert.Equal(1, tomorrow.Steps[0].Day);
        session.EndTurn();
        session.EndTurn();
        var today = Assert.IsType<HeroPath>(plans.Remaining(Blue, A));
        Assert.Equal(0, today.Steps[0].Day);
        Assert.Equal(target, today.Destination);
    }

    [Fact]
    public void RoutePlans_KeepSeparateWalksAcrossSelectionsAndTurns()
    {
        var session = Start(Create("A.....B", "C......"));
        var plans = session.RoutePlans;
        var target = new MapPosition(5, 0);
        plans.Select(Blue, A);
        Assert.NotNull(plans.Plan(Blue, A, target));
        session.Execute(new MoveHeroCommand(Blue, A, target, StopAfter: 2)).ThrowIfRejected();
        plans.Select(Blue, C);
        Assert.NotNull(plans.Plan(Blue, C, new MapPosition(3, 1)));
        session.EndTurn();
        Assert.Null(plans.Remaining(Red, A));
        plans.Select(Red, B);
        session.EndTurn();
        Assert.Equal(C, plans.ForTurn(Blue));
        Assert.Equal(new MapPosition(3, 1), plans.Remaining(Blue, C)?.Destination);
        plans.Select(Blue, A);
        var remaining = Assert.IsType<HeroPath>(plans.Remaining(Blue, A));
        Assert.Equal(3, remaining.Steps.Count);
        Assert.Equal(target, remaining.Destination);
        Assert.True(session.MoveTo(A, remaining.Destination).Arrived);
        Assert.Null(plans.Remaining(Blue, A));
        Assert.Null(plans.ForTurn(Blue));
        plans.Forget(Blue, C);
        Assert.Null(plans.Remaining(Blue, C));
    }

    [Fact]
    public void RoutePlans_ResumeFromTheForwardLandingAndRecheckExpiredFlight()
    {
        var state = Create("A~~..~..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        var plans = session.RoutePlans;
        var target = new MapPosition(7, 0);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.NotNull(plans.Plan(Blue, A, target));
        session.Execute(new MoveHeroCommand(Blue, A, target, StopAfter: 1)).ThrowIfRejected();
        Assert.Equal(new MapPosition(3, 0), hero.Position);
        Assert.Equal(4, plans.Remaining(Blue, A)?.Steps.Count);
        session.EndTurn();
        session.EndTurn();
        Assert.Null(plans.Remaining(Blue, A));
        Assert.Equal(target, plans.Destination(Blue, A));
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.True(session.MoveTo(A, plans.Remaining(Blue, A)!.Destination).Arrived);
        Assert.Null(plans.Remaining(Blue, A));
    }

    [Fact]
    public void ManualStop_WalkCommitsOnlyTheCurrentStep()
    {
        var state = Create("A.....B");
        var session = Start(state);
        var hero = state.GetHero(A);
        var movement = hero.MovementPoints;
        var completed = new List<CommandExecuted>();
        session.Events.Subscribe<CommandExecuted>(completed.Add);
        Assert.False(session.Execute(new MoveHeroCommand(Blue, A, new MapPosition(5, 0), StopAfter: 0)).IsAccepted);
        var result = session.Execute(new MoveHeroCommand(Blue, A, new MapPosition(5, 0), StopAfter: 1));
        Assert.Equal(new MovementOutcome(1, MoveResult.Moved, false), result.Outcome);
        Assert.True(Assert.Single(completed).ContinueRoute);
        Assert.Equal(new MapPosition(1, 0), hero.Position);
        Assert.Equal(movement - 100, hero.MovementPoints);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 5)]
    [InlineData(4, 5)]
    [InlineData(5, 5)]
    [InlineData(6, 6)]
    public void ManualStop_FlightOnlyLandsAhead(int stop, int landing)
    {
        var state = Create("A.~~~..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var movement = hero.MovementPoints;
        var moves = new List<HeroMoved>();
        session.Events.Subscribe<HeroMoved>(moves.Add);
        var result = session.Execute(new MoveHeroCommand(Blue, A, new MapPosition(6, 0), StopAfter: stop));
        Assert.Equal(new MovementOutcome(landing, MoveResult.Moved, landing == 6), result.Outcome);
        Assert.Equal(new MapPosition(landing, 0), Assert.Single(moves).To);
        Assert.Equal(movement - 100 * landing, hero.MovementPoints);
        Assert.True(hero.IsFlying);
    }

    [Fact]
    public void Fly_ChangesOrdinaryMovementUntilTheNextTurn()
    {
        var state = Create("A~~.s~..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        var mana = hero.Mana;
        var movement = hero.MovementPoints;
        var target = new MapPosition(6, 0);
        Assert.Null(session.Movement.FindPath(A, target));
        Assert.False(AdventureMagic.NeedsTarget(state, hero, AdventureMagic.Fly));
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.True(hero.IsFlying);
        Assert.Equal(new MapPosition(0, 0), hero.Position);
        Assert.False(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.Equal(mana - 25, hero.Mana);
        Assert.Equal(movement - 500, hero.MovementPoints);
        var finder = new PathFinder(state);
        Assert.Equal(600, session.Movement.FindPath(A, target)?.TotalCost);
        Assert.Equal(600, finder.CostsFrom(A).CostTo(target));
        Assert.Equal(600, finder.CostsTo(A, target).CostFrom(hero.Position));
        Assert.Null(finder.FindPath(A, new MapPosition(1, 0)));
        Assert.True(session.MoveTo(A, new MapPosition(3, 0)).Arrived);
        Assert.True(session.MoveTo(A, target).Arrived);
        Assert.Equal(movement - 1100, hero.MovementPoints);

        session.EndTurn();
        session.EndTurn();
        Assert.False(hero.IsFlying);
        Assert.Null(session.Movement.FindPath(A, new MapPosition(0, 0)));
        Assert.Equal(MoveResult.Impassable, session.Step(A, Direction.West));
    }

    [Theory]
    [InlineData(299, false)]
    [InlineData(300, true)]
    public void Fly_MustPayForTheWholeCrossingBeforeLeavingLand(int budget, bool canLand)
    {
        var state = Create("A~~..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        hero.MovementPoints = 500 + budget;
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var land = new MapPosition(3, 0);
        var finder = new PathFinder(state);
        Assert.Equal(canLand, finder.FindPath(A, land) is not null);
        Assert.Equal(canLand, finder.CostsFrom(A).CostTo(land).HasValue);
        Assert.Equal(canLand, finder.DayReach(hero, budget, RouteView.Owner).Contains(land));
        Assert.Equal(canLand ? MoveResult.Moved : MoveResult.NotEnoughMovementPoints, session.Step(A, Direction.East));
        Assert.Equal(canLand ? land : new MapPosition(0, 0), hero.Position);
        Assert.Equal(canLand ? 0 : budget, hero.MovementPoints);
    }

    [Fact]
    public void Fly_CrossesSceneryButCannotStopOnItOrCrossRock()
    {
        var state = Create("A~..#..B", "##.#####", "##.#####");
        var hero = Mage(state, AdventureMagic.Fly);
        Add<Scenery>(state, "scenery.wall.v3", 2, 0);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.Null(session.Movement.FindPath(A, new MapPosition(2, 0)));
        Assert.Null(session.Movement.FindPath(A, new MapPosition(5, 0)));
        Assert.True(session.MoveTo(A, new MapPosition(3, 0)).Arrived);
        Assert.Equal(MoveResult.Impassable, session.Step(A, Direction.East));
        Assert.Equal(new MapPosition(3, 0), hero.Position);
    }

    [Fact]
    public void Fly_LandsBesideAPickup_AndPaysForTheFinalStep()
    {
        var state = Create("A~...B");
        var hero = Mage(state, AdventureMagic.Fly);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 3, 0);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var before = hero.MovementPoints;
        var moves = new List<HeroMoved>();
        session.Events.Subscribe<HeroMoved>(moves.Add);
        Assert.Equal(300, new PathFinder(state).CostsFrom(A).CostTo(pile.Position));

        var outcome = session.MoveTo(A, pile.Position);

        Assert.Equal(new MovementOutcome(2, MoveResult.CollectedFromAdjacent, Arrived: false), outcome);
        Assert.Equal(new MapPosition(2, 0), hero.Position);
        Assert.Equal(before - 300, hero.MovementPoints);
        Assert.Single(moves);
        Assert.Null(state.FindObject(pile.Id));
    }

    [Fact]
    public void Fly_CanPassOverAPickup_ButCannotCollectFromOverWater()
    {
        var state = Create("A~.~..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 2, 0);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var finder = new PathFinder(state);
        Assert.Null(finder.FindPath(A, pile.Position));
        Assert.Null(finder.CostsFrom(A).CostTo(pile.Position));
        Assert.True(session.MoveTo(A, new MapPosition(4, 0)).Arrived);
        Assert.Equal(new MapPosition(4, 0), hero.Position);
        Assert.Same(pile, state.FindObject(pile.Id));
    }

    [Fact]
    public void Fly_ContinuesAcrossLandAndGuardZonesUntilTheDestination()
    {
        var state = Create("A...~...B", ".........");
        Mage(state, AdventureMagic.Fly);
        var guard = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 2, 1);
        (guard.Creature, guard.Count, guard.Disposition) = (BuiltInCreatures.Wolf, 50, GuardDisposition.Savage);
        var session = Start(state);
        var moves = new List<HeroMoved>();
        session.Events.Subscribe<HeroMoved>(moves.Add);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var target = new MapPosition(6, 0);
        Assert.Equal(600, new PathFinder(state).CostsFrom(A).CostTo(target));
        Assert.True(session.MoveTo(A, target).Arrived);
        Assert.Equal(Enumerable.Range(1, 5).Select(x => new MapPosition(x, 0)), Assert.Single(moves).FlightPath);
        Assert.Null(state.Battle);
        Assert.Null(state.PendingDecision);
    }

    [Theory]
    [InlineData("A.......B..", 3, 300)] // clear ground at first sight
    [InlineData("A..~~...B..", 5, 500)] // the bank behind is closer
    [InlineData("A.~~....B..", 4, 400)] // forward one tile
    [InlineData("A..~....B..", 4, 400)] // equally close, keep going
    [InlineData("A~~~~~.B...", 6, 600)] // only the destination is ahead
    public void Fly_WhenAnEnemyIsSpotted_LandsOnTheFirstPassableTileAhead(string row, int landing, int spent)
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog), row);
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var movement = hero.MovementPoints;
        var moves = new List<HeroMoved>();
        session.Events.Subscribe<HeroMoved>(moves.Add);
        var outcome = session.MoveTo(A, new MapPosition(6, 0));
        Assert.Equal(landing == 6, outcome.Arrived);
        Assert.Equal(Enumerable.Range(1, landing - 1).Select(x => new MapPosition(x, 0)), Assert.Single(moves).FlightPath);
        Assert.Equal(outcome.Arrived ? MoveResult.Moved : MoveResult.EnemySpotted, outcome.StopReason);
        Assert.Equal(new MapPosition(landing, 0), hero.Position);
        Assert.Equal(movement - spent, hero.MovementPoints);
    }

    [Fact]
    public void Fly_DirectionalCrossingContinuesToTheFarBankWhenAnEnemyAppears()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog), "A~~~~.B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        hero.MovementPoints = 1000;
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.East));
        Assert.Equal(new MapPosition(5, 0), hero.Position);
        Assert.Equal(0, hero.MovementPoints);
    }

    [Fact]
    public void ManualStop_OverWaterCanTriggerCombatOnTheFarBank()
    {
        var state = Create("A..~~~..B", ".........");
        var hero = Mage(state, AdventureMagic.Fly);
        var guard = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 6, 1);
        (guard.Creature, guard.Count, guard.Disposition) = (BuiltInCreatures.Wolf, 50, GuardDisposition.Savage);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var result = session.Execute(new MoveHeroCommand(Blue, A, new MapPosition(7, 0), StopAfter: 3));
        Assert.Equal(MoveResult.GuardEncountered, Assert.IsType<MovementOutcome>(result.Outcome).StopReason);
        Assert.Equal(new MapPosition(6, 0), hero.Position);
        Assert.NotNull(state.Battle);
    }

    [Fact]
    public void Fly_ForcedLandingInAGuardedAreaStartsCombatOnTheLandingTile()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog), "A..~~~..B", ".........");
        var hero = Mage(state, AdventureMagic.Fly);
        var guard = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 6, 1);
        (guard.Creature, guard.Count, guard.Disposition) = (BuiltInCreatures.Wolf, 50, GuardDisposition.Savage);
        var session = Start(state);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var outcome = session.MoveTo(A, new MapPosition(7, 0));
        Assert.Equal(MoveResult.GuardEncountered, outcome.StopReason);
        Assert.Equal(new MapPosition(6, 0), hero.Position);
        Assert.NotNull(state.Battle);
    }

    [Fact]
    public void Fly_UsesDiagonalCostsAndRoutesAroundRock()
    {
        var state = Create("A#..B", ".~...", ".....");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        hero.MovementPoints = 782;
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        Assert.True(session.MoveTo(A, new MapPosition(2, 2)).Arrived);
        Assert.Equal(0, hero.MovementPoints);
    }

    [Fact]
    public void Fly_CanBendAroundRockWithoutTouchingDownOnWater()
    {
        var state = Create("A~#~.B", "#~~~##");
        Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        var moves = new List<EternalWars.Core.Domain.Events.HeroMoved>();
        session.Events.Subscribe<EternalWars.Core.Domain.Events.HeroMoved>(moves.Add);
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var target = new MapPosition(4, 0);
        var route = session.Movement.FindPath(A, target)!;
        Assert.Contains(route.Steps, step => step.Position == new MapPosition(2, 1));
        Assert.True(session.MoveTo(A, target).Arrived);
        Assert.Equal(route.Steps.SkipLast(1).Select(s => s.Position), Assert.Single(moves).FlightPath);
    }

    [Fact]
    public void Fly_EndsAtTheDayBoundaryAndTomorrowUsesOrdinaryTerrainCosts()
    {
        var state = Create("A~.s..B");
        var hero = Mage(state, AdventureMagic.Fly);
        var session = Start(state);
        hero.MovementPoints = 700;
        Assert.True(Cast(session, AdventureMagic.Fly).IsAccepted);
        var target = new MapPosition(4, 0);
        var path = session.Movement.FindPath(A, target)!;
        Assert.Equal([0, 0, 1, 1], path.Steps.Select(s => s.Day));
        Assert.True(path.Steps[^1].Cost > 100);
        Assert.False(session.MoveTo(A, target).Arrived);
        Assert.Equal(new MapPosition(2, 0), hero.Position);
    }

    [Fact]
    public void DimensionDoor_LandsOnlyOnExploredFreeGround_OnceADay()
    {
        var state = Create("A..#..........", "..............", "..............", ".............B");
        var hero = Mage(state, AdventureMagic.DimensionDoor);
        hero.Knowledge = 20;
        var session = Start(state);

        Assert.False(Cast(session, AdventureMagic.DimensionDoor, new MapPosition(3, 0)).IsAccepted); // rock
        var before = (hero.Position, hero.Mana, hero.MovementPoints);
        Assert.Contains("blocked", Cast(session, AdventureMagic.DimensionDoor, new MapPosition(5, 0)).Error);
        Assert.Equal(before, (hero.Position, hero.Mana, hero.MovementPoints));
        Assert.True(Cast(session, AdventureMagic.DimensionDoor, new MapPosition(2, 2)).IsAccepted);
        Assert.Contains("once a day", Cast(session, AdventureMagic.DimensionDoor, new MapPosition(8, 2)).Error);

        session.EndTurn();
        session.EndTurn();
        Assert.True(Cast(session, AdventureMagic.DimensionDoor, new MapPosition(8, 2)).IsAccepted);

        // Before anything is explored (a game not started): the tile is under the fog.
        var fogged = Create("A..................", "................B.");
        Assert.Contains("explored", AdventureMagic.Refusal(fogged, Mage(fogged, AdventureMagic.DimensionDoor), AdventureMagic.DimensionDoor, new MapPosition(6, 0))?.Text);
    }

    [Fact]
    public void ViewTerrain_RevealsTwelveTilesAround()
    {
        var state = Create(new[] { "A............................." }.Concat(Enumerable.Repeat("..............................", 29)).Append(".............................B").ToArray());
        Mage(state, AdventureMagic.ViewTerrain);
        var session = Start(state, revealAll: false);
        var edge = new MapPosition(12, 0); // the radius is round
        Assert.False(state.Fog.IsExplored(Blue, edge));

        Assert.True(Cast(session, AdventureMagic.ViewTerrain).IsAccepted);

        Assert.True(state.Fog.IsExplored(Blue, edge));
        Assert.False(state.Fog.IsExplored(Blue, new MapPosition(20, 20)));
    }

    [Fact]
    public void PathfindersCall_MakesSwampNative_UntilTheDayEnds()
    {
        var state = Create("Assssssss", "........B");
        var hero = Mage(state, AdventureMagic.PathfindersCall);
        var session = Start(state);
        var swamp = MovementRules.StepCost(state, hero, new MapPosition(1, 0), new MapPosition(2, 0), Direction.East);
        Assert.True(swamp > TerrainCatalog.NativeCost);

        Assert.True(Cast(session, AdventureMagic.PathfindersCall).IsAccepted);
        Assert.Equal(TerrainCatalog.NativeCost, MovementRules.StepCost(state, hero, new MapPosition(1, 0), new MapPosition(2, 0), Direction.East));

        session.EndTurn();
        session.EndTurn();
        Assert.Equal(swamp, MovementRules.StepCost(state, hero, new MapPosition(1, 0), new MapPosition(2, 0), Direction.East));
    }
}
