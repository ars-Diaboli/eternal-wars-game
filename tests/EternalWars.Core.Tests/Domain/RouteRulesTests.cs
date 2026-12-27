using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The one passability rule (<see cref="RouteRules"/>) over the cases its old copies disagreed on (the path finder, the threat map, the AI's
/// exploring), and the AI's callers asking it: the threat map (an enemy's day of reach) and the exploring flood.
/// </summary>
public class RouteRulesTests
{
    private static MapPosition P(int x, int y, int level = 0) => new(x, y, level);

    private static AiContext Context(GameSession session) => new(session, AiWeights.Default, controlHumanSlots: true);

    private static string ExploreLine(GameSession session)
    {
        var ai = Context(session);
        return new TargetValuer(ai, new ThreatMap(ai)).Explain(A, 0).Single(l => l.StartsWith("  explore: ", StringComparison.Ordinal));
    }

    // The rule ---------------------------------------------------------------------------------------------

    [Fact]
    public void Ground_TerrainAndBlockedCells_StopEveryView()
    {
        var state = Create("A.~#....", "........");
        Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 4, 1); // B V B on (4..6, 1)
        Start(state);
        var hero = state.GetHero(A);

        foreach (var view in new[] { RouteView.Owner, RouteView.Full })
        {
            Assert.True(RouteRules.Passable(state, hero, P(1, 0), view));
            Assert.False(RouteRules.Passable(state, hero, P(2, 0), view)); // water: no boats
            Assert.False(RouteRules.Passable(state, hero, P(3, 0), view)); // rock
            Assert.False(RouteRules.Passable(state, hero, P(4, 1), view)); // an object's blocked cell
            Assert.True(RouteRules.Passable(state, hero, P(5, 1), view)); // its entrance
            Assert.False(RouteRules.Passable(state, hero, P(-1, 0), view));
            Assert.Null(RouteRules.TargetKind(state, hero, P(2, 0), view));
        }
    }

    [Fact]
    public void UnexploredGround_IsPassable_OnlyInTheFullView()
    {
        var state = Create("A" + new string('.', 20));
        Start(state, revealAll: false);
        var hero = state.GetHero(A);
        var far = P(20, 0);

        Assert.False(state.Fog.IsExplored(Blue, far));
        Assert.False(RouteRules.Passable(state, hero, far, RouteView.Owner));
        Assert.Null(RouteRules.TargetKind(state, hero, far, RouteView.Owner));
        Assert.True(RouteRules.Passable(state, hero, far, RouteView.Full));
        Assert.Equal(RouteEnd.Plain, RouteRules.TargetKind(state, hero, far, RouteView.Full));
    }

    [Theory]
    [InlineData(BuiltInMapObjects.BorderGate)]
    [InlineData(BuiltInMapObjects.BorderGuard)]
    public void AKeyOpensAGateButTheGuardStillNeedsAnInteraction(string kind)
    {
        var state = Create("A.....B");
        var post = AddAtEntrance<BorderPost>(state, BuiltInMapObjects.ColouredId(kind, ObjectColour.Green), 3, 0);
        Start(state);
        var hero = state.GetHero(A);

        Assert.False(RouteRules.Passable(state, hero, P(3, 0), RouteView.Owner));
        Assert.False(RouteRules.Passable(state, hero, P(3, 0), RouteView.Full));

        state.GetPlayer(Blue).AddKey(ObjectColour.Green);

        Assert.Equal(post.IsGate, RouteRules.Passable(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(post.IsGate ? Onward.Walk : Onward.Visit, RouteRules.After(RouteMap.Live(state), hero, P(3, 0), teleported: false).Onward);
        Assert.Equal(post.IsGate, RouteRules.WalksOver(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(post.IsGate ? RouteEnd.Plain : RouteEnd.Encounter, RouteRules.TargetKind(state, hero, P(3, 0), RouteView.Owner));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(30, false)]
    public void AQuestGate_IsAPass_ToAHeroMeetingItsQuest_AndABump_ToOthers(int level, bool meets)
    {
        var state = Create("A.....B", ".......");
        var gate = AddAtEntrance<QuestSite>(state, BuiltInMapObjects.QuestGate, 3, 0);
        gate.Quest = "barrier";
        Add<QuestSite>(state, BuiltInMapObjects.QuestGuard, 3, 1);
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events =
            [
                new MapEventDefinition("barrier", MapEventKind.Quest, [])
                {
                    Stages = [new QuestStage(new CompareCondition(new QuantityExpr(Quantity.HeroLevel), CompareOp.GreaterOrEqual, new NumberExpr(level)), "Pass.", [])],
                },
            ],
        });
        Start(state);
        var hero = state.GetHero(A);

        Assert.Equal(meets, RouteRules.Passable(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(meets ? RouteEnd.Plain : RouteEnd.Encounter, RouteRules.TargetKind(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(meets, RouteRules.WalksOver(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(!meets, RouteRules.StandsInTheWay(state, hero, P(3, 0), RouteView.Owner));

        // A Quest Guard stops everyone: the route may only bump into it.
        Assert.False(RouteRules.Passable(state, hero, P(3, 1), RouteView.Full));
        Assert.Equal(RouteEnd.Encounter, RouteRules.TargetKind(state, hero, P(3, 1), RouteView.Full));
    }

    [Fact]
    public void OtherHeroes_StandInTheWay_WhenTheRouteKnowsOfThem()
    {
        var state = Create(GameOptions.Default with { FogMode = FogMode.ShroudWithRefog }, "A.C" + new string('.', 12) + "B");
        Start(state);
        state.Fog.SetSight(Blue, [P(0, 0), P(1, 0), P(2, 0), P(3, 0)]); // Red's hero is out of Blue's sight
        var hero = state.GetHero(A);
        var red = state.GetHero(B).Position;

        // The own hero is always known: a meeting, never passed.
        Assert.False(RouteRules.Passable(state, hero, P(2, 0), RouteView.Owner));
        Assert.Equal(RouteEnd.Encounter, RouteRules.TargetKind(state, hero, P(2, 0), RouteView.Owner));

        // An unseen enemy is unknown to the owner's routes (they run into it), but stands in the way of the full view's.
        Assert.True(RouteRules.Passable(state, hero, red, RouteView.Owner));
        Assert.Equal(RouteEnd.Plain, RouteRules.TargetKind(state, hero, red, RouteView.Owner));
        Assert.False(RouteRules.Passable(state, hero, red, RouteView.Full));
        Assert.Equal(RouteEnd.Encounter, RouteRules.TargetKind(state, hero, red, RouteView.Full));

        // An ally's hero is neither passed nor a target.
        var allied = Create("A.B");
        allied.Setup.AssignTeams(new Dictionary<PlayerId, TeamId> { [Blue] = new(0), [Red] = new(0) });
        Start(allied);
        Assert.Null(RouteRules.TargetKind(allied, allied.GetHero(A), P(2, 0), RouteView.Owner));
        Assert.False(RouteRules.Passable(allied, allied.GetHero(A), P(2, 0), RouteView.Owner));
        Assert.True(RouteRules.StandsInTheWay(allied, allied.GetHero(A), P(2, 0), RouteView.Owner));
    }

    [Fact]
    public void AGuardedTile_EndsTheRoute_ExceptTheStepOntoItsMonster()
    {
        var state = Create("A.......B");
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 4, 0);
        Start(state);
        var hero = state.GetHero(A);

        Assert.True(RouteRules.Passable(state, hero, P(3, 0), RouteView.Owner)); // a route may end there (the encounter)
        Assert.Equal(Onward.Guarded, RouteRules.After(RouteMap.Live(state), hero, P(3, 0), teleported: false).Onward);
        Assert.Equal(Onward.Guarded, RouteRules.After(RouteMap.Live(state), hero, P(3, 0), teleported: true).Onward);
        Assert.False(RouteRules.WalksOver(state, hero, P(3, 0), RouteView.Owner));
        Assert.Equal(Direction.East, RouteRules.GuardEdge(RouteMap.Live(state), P(3, 0), monster.VisitPosition));
        Assert.Null(RouteRules.GuardEdge(RouteMap.Live(state), P(2, 0), monster.VisitPosition)); // not guarded by it

        // The map analysis's scout judges the tile by what stands on it.
        Assert.Equal(Onward.Visit, RouteRules.After(RouteMap.Live(state), hero, monster.VisitPosition, teleported: false, pastGuards: true).Onward);
        Assert.Equal(Onward.Walk, RouteRules.After(RouteMap.Live(state), hero, P(3, 0), teleported: false, pastGuards: true).Onward);
    }

    [Fact]
    public void AnEntrance_EndsTheRoute_UnlessItIsHarmless_OrAGarrisonThatLetsThePlayerThrough()
    {
        var state = Create("A.........", "..........", ".........B");
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Ore), 1, 0);
        Add<MagiEye>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Green), 2, 0);
        Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 3, 0); // entrance (3,1)
        var own = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 5, 0); // entrance (6,0)
        own.Owner = Blue;
        var theirs = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 5, 2); // entrance (6,2)
        theirs.Owner = Red;
        Start(state);
        var hero = state.GetHero(A);

        Onward After(MapPosition tile) => RouteRules.After(RouteMap.Live(state), hero, tile, teleported: false).Onward;
        Assert.Equal(Onward.Visit, After(P(1, 0)));
        Assert.Equal(Onward.Walk, After(P(2, 0)));
        Assert.Equal(Onward.Walk, After(P(3, 1)));
        Assert.Equal(Onward.Walk, After(own.VisitPosition));
        Assert.Equal(Onward.Visit, After(theirs.VisitPosition));
        Assert.Equal(Onward.Walk, RouteRules.After(RouteMap.Live(state), hero, P(1, 0), teleported: true).Onward); // landed by a jump: visited already
        Assert.Equal(Onward.Visit, RouteRules.After(RouteMap.Live(state), state.GetHero(B), own.VisitPosition, teleported: false).Onward);
    }

    [Fact]
    public void AGate_TakesTheRouteToItsExit_OnAnotherLevel_WhenTheExitCanBeStoodOn()
    {
        var state = CreateLevels(
            ["A......", ".......", "....B.."],
            [".......", ".C.....", "......."]);
        var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 2, 0); // entrance (3,1,0)
        var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 0, 0, 1); // entrance (1,1,1), where C stands
        var unlinked = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 4, 1, 1); // entrance (5,2,1)
        Link(surface, underground);
        Start(state);
        var hero = state.GetHero(A);

        Assert.Equal((Onward.Teleport, (MapObjectId?)surface.Id), RouteRules.After(RouteMap.Live(state), hero, surface.VisitPosition, teleported: false));
        Assert.False(RouteRules.WalksOver(state, hero, surface.VisitPosition, RouteView.Owner));
        Assert.Equal(surface.VisitPosition, RouteRules.TeleportExit(RouteMap.Of(state, hero.Owner, RouteView.Owner), hero, underground.Id)); // up a level
        Assert.Equal(0, surface.VisitPosition.Level);
        Assert.Null(RouteRules.TeleportExit(RouteMap.Of(state, hero.Owner, RouteView.Owner), hero, surface.Id)); // C stands on the exit below
        Assert.Null(RouteRules.TeleportExit(RouteMap.Of(state, hero.Owner, RouteView.Full), hero, unlinked.Id)); // a dead end
    }

    // The callers ------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheThreatMap_PassesTheEnemysOwnGarrison_AsItsRoutesDo(bool enemys)
    {
        var state = Create("..........#.......", "A...............B.", "..........#.......");
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.VerticalGarrison, 10, 0); // B V B down column 10, the wall's only way
        garrison.Owner = enemys ? Red : Blue;
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var ai = Context(Start(state));
        var threats = new ThreatMap(ai);
        var power = ai.ArmyPower(ai.Seen(state.GetHero(B)));

        Assert.Equal(power, threats.Danger(Blue, garrison.VisitPosition));
        Assert.Equal(enemys ? power : 0, threats.Danger(Blue, P(8, 1)));
        Assert.Equal(enemys, new PathFinder(state).FindPath(B, P(8, 1), respectFog: false) is not null);
    }

    [Fact]
    public void TheThreatMap_GoesThroughAGate_ToTheOtherLevel()
    {
        var state = CreateLevels(
            ["A.......", "........", "......B."],
            ["........", "........", "........"]);
        var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 3, 0); // entrance (4,1,0)
        var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 3, 0, 1); // entrance (4,1,1)
        Link(surface, underground);
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var ai = Context(Start(state));
        var threats = new ThreatMap(ai);
        var power = ai.ArmyPower(ai.Seen(state.GetHero(B)));

        Assert.Equal(power, threats.Danger(Blue, P(6, 2, 1)));
        Assert.Contains(P(6, 2, 1), threats.ReachOf(state.GetHero(B)));
    }

    [Fact]
    public void TheThreatMap_ReachesAMonsterTheEnemyCouldAttack_NotPastIt()
    {
        var state = Create("A" + new string('.', 18) + "B");
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 12, 0);
        var ai = Context(Start(state));
        var threats = new ThreatMap(ai);
        var power = ai.ArmyPower(ai.Seen(state.GetHero(B)));

        Assert.Equal(power, threats.Danger(Blue, P(13, 0))); // the guarded tile: the encounter
        Assert.Equal(power, threats.Danger(Blue, monster.VisitPosition)); // the monster, attacked from there
        Assert.Equal(0, threats.Danger(Blue, P(11, 0)));
    }

    [Fact]
    public void Exploring_WalksOverWhatIsHarmlessToWalkOver()
    {
        var state = Create("A" + new string('.', 29), new string('#', 30), new string('.', 29) + "B");
        Add<MagiEye>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Green), 3, 0);
        var session = Start(state, revealAll: false);
        state.Fog.MarkExplored(Blue, Enumerable.Range(0, 15).SelectMany(x => new[] { P(x, 0), P(x, 1), P(x, 2) }));

        Assert.StartsWith("  explore: (14,0,L0) cost ", ExploreLine(session), StringComparison.Ordinal);
    }

    [Fact]
    public void Exploring_RunsIntoAHeroTheOwnerCannotSee_AsItsRoutesDo()
    {
        var state = Create(GameOptions.Default with { FogMode = FogMode.ShroudWithRefog }, "A" + new string('.', 8) + "B" + new string('.', 20), new string('#', 30));
        var session = Start(state, revealAll: false);
        state.Fog.MarkExplored(Blue, Enumerable.Range(0, 15).SelectMany(x => new[] { P(x, 0), P(x, 1) }));
        state.Fog.SetSight(Blue, [.. Enumerable.Range(0, 5).Select(x => P(x, 0))]);

        Assert.False(state.CanSee(Blue, state.GetHero(B)));
        Assert.StartsWith("  explore: (14,0,L0) cost ", ExploreLine(session), StringComparison.Ordinal);

        state.Fog.SetSight(Blue, [.. Enumerable.Range(0, 10).Select(x => P(x, 0))]); // now seen: it stands in the way
        Assert.Equal("  explore: nothing", ExploreLine(session));
    }
}
