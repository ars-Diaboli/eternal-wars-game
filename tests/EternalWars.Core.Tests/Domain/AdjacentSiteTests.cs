using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class AdjacentSiteTests
{
    [Theory]
    [InlineData(BuiltInCreatures.Footman)]
    [InlineData(BuiltInCreatures.Imp)]
    public void TheDwellingRecruitsOnlyForThePaidVisitor_UntilDepartureOrCapture(string line)
    {
        var state = Create(".....", ".....", ".AB..", ".....");
        var dwelling = AddDwelling(state, line, 0, 0);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 10000);
        var session = Start(state);
        var hero = state.GetHero(A);
        var buy = new RecruitAtDwellingCommand(Blue, dwelling.Id, 1);
        Assert.False(session.Execute(buy).IsAccepted);
        Assert.False(RouteRules.Passable(state, hero, dwelling.VisitPosition, RouteView.Owner));
        var before = hero.MovementPoints;
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(A, Direction.North));
        Assert.Equal(before - 100, hero.MovementPoints);
        Assert.Equal(new MapPosition(1, 2), hero.Position);
        Assert.Null(state.HeroAt(dwelling.VisitPosition));
        Assert.True(session.Execute(buy).IsAccepted);
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.West));
        Assert.False(session.Execute(buy).IsAccepted);
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(A, Direction.NorthEast));
        session.EndTurn();
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(B, Direction.NorthWest));
        Assert.Equal(Red, dwelling.Owner);
        Assert.Null(MapObjectVisitors.At(state, dwelling, Blue));
        Assert.Equal(B, MapObjectVisitors.At(state, dwelling, Red)?.Id);
        session.EndTurn();
        Assert.False(session.Execute(buy).IsAccepted);
    }

    [Fact]
    public void ThePayingVisitorUsesTheMarketUntilAnotherVisitOrMovement()
    {
        var state = Create(".....", ".....", ".AC..", "....B");
        var market = Add<Marketplace>(state, BuiltInMapObjects.Marketplace, 0, 0);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 10000);
        var session = Start(state);
        var buy = new TradeResourceCommand(Blue, ResourceType.Ore, TradeDirection.Buy, 1, market.Id);
        Assert.False(session.Execute(buy).IsAccepted);

        var points = state.GetHero(A).MovementPoints;
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(A, Direction.North));
        Assert.Equal(points - 100, state.GetHero(A).MovementPoints);
        Assert.Equal(A, MapObjectVisitors.At(state, market, Blue)?.Id);
        Assert.Null(state.GetHero(A).ForViewer(Red).AdjacentVisit);
        Assert.Null(MapObjectVisitors.At(state, market, Red));
        Assert.True(session.Execute(buy).IsAccepted);
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(C, Direction.NorthWest));
        Assert.Null(state.GetHero(A).AdjacentVisit);
        Assert.Equal(C, MapObjectVisitors.At(state, market, Blue)?.Id);
        // Even a step that leaves the hero beside the market ends the paid visit.
        Assert.Equal(MoveResult.Moved, session.Step(C, Direction.North));
        Assert.Null(MapObjectVisitors.At(state, market, Blue));
        Assert.False(session.Execute(buy).IsAccepted);
    }

    [Fact]
    public void SanctuaryProtectsOnlyTheVisitorAndReleasesOnDeparture()
    {
        var state = Create(".....", ".....", ".AB..", ".....");
        var site = Add<Sanctuary>(state, BuiltInMapObjects.Sanctuary, 0, 0);
        var session = Start(state);
        var hero = state.GetHero(A);
        Assert.False(Sanctuary.Protects(state, hero.Position));
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(A, Direction.North));
        Assert.True(Sanctuary.Protects(state, hero.Position));
        Assert.Null(state.HeroAt(site.VisitPosition));
        session.EndTurn();
        var points = state.GetHero(B).MovementPoints;
        Assert.Equal(MoveResult.Occupied, session.Step(B, Direction.West));
        Assert.Equal(MoveResult.Occupied, session.Step(B, Direction.NorthWest));
        Assert.Equal(points, state.GetHero(B).MovementPoints);
        session.EndTurn();
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.South));
        Assert.False(Sanctuary.Protects(state, hero.Position));
        Assert.Null(hero.AdjacentVisit);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AOneWayPortalPaysFromLandAndContinuesFromItsExit(bool flying)
    {
        var state = Create("...#....", "A..#....", "...#...B");
        var entrance = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 2, 1);
        var exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 5, 0);
        entrance.Exit = exit.Id;
        if (flying)
        {
            state.GetHero(A).AddStatus(new HeroStatus("fly", HeroStatusKind.Flight, 1, StatusExpiry.EndOfWeek));
        }

        var session = Start(state);
        var finder = new PathFinder(state);
        var target = new MapPosition(6, 1);
        var hero = state.GetHero(A);
        var points = hero.MovementPoints;
        Assert.False(RouteRules.Passable(state, hero, entrance.VisitPosition, RouteView.Owner));
        Assert.Equal(300, finder.FindPath(A, target)?.TotalCost);
        Assert.Equal(300, finder.CostsFrom(A).CostTo(target));
        Assert.Equal(300, finder.CostsTo(A, target).CostFrom(hero.Position));
        var jumps = new List<HeroTeleported>();
        session.Events.Subscribe<HeroTeleported>(jumps.Add);
        Assert.True(session.MoveTo(A, target).Arrived);
        Assert.Equal(target, hero.Position);
        Assert.Equal(points - 300, hero.MovementPoints);
        Assert.Equal([new HeroTeleported(A, new MapPosition(1, 1), exit.VisitPosition)], jumps);
    }

    [Fact]
    public void TheAnalysisScoutCanCrossAClearedPrisonButNotAPermanentSign()
    {
        var state = Create("A.....B");
        Add<Prison>(state, BuiltInMapObjects.Prison, 1, 0);
        Add<SignPost>(state, BuiltInMapObjects.Sign, 3, 0);
        Start(state);
        var hero = state.GetHero(A);
        var paths = new PathFinder(state);
        var scout = paths.CostsFor(hero, hero.Position, respectFog: false, passThrough: true);
        Assert.Equal(200, scout.CostTo(new MapPosition(2, 0)));
        Assert.Null(scout.CostTo(new MapPosition(4, 0)));
        Assert.Null(paths.FindPath(A, new MapPosition(2, 0)));
    }

    [Fact]
    public void AnEmptyArmyCannotChallengeAMineFromBesideIt()
    {
        var state = Create(".....", ".....", ".A...", "....B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 0, 0);
        mine.Guard = new GuardStack(BuiltInCreatures.Wolf, 2);
        var hero = state.GetHero(A);
        hero.Army.Set(0, null);
        var session = Start(state);
        var points = hero.MovementPoints;
        Assert.Equal(MoveResult.NoArmy, session.Step(A, Direction.North));
        Assert.Equal(points, hero.MovementPoints);
        Assert.Null(mine.Owner);
        Assert.Null(state.Battle);
    }

    [Fact]
    public void AClassicGuardStillDefendsAMineWhenApproachedDiagonally()
    {
        var state = Create(".....", ".....", "A....", "....B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 0, 0);
        Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 1, 2);
        var session = Start(state);
        var points = state.GetHero(A).MovementPoints;
        Assert.Equal(MoveResult.GuardEncountered, session.Step(A, Direction.NorthEast));
        Assert.Equal(points, state.GetHero(A).MovementPoints);
        Assert.Null(mine.Owner);
    }
}
