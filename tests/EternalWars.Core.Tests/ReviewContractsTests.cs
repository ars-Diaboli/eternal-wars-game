using System.Text.Json.Nodes;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests;

public class ReviewContractsTests
{
    [Fact]
    public void MigrationsKeepTheirHistoricalOutput()
    {
        var ground = JsonNode.Parse("""{"width":4,"height":3,"terrain":[["gggh","ghhh","hhhg"]]}""")!.AsObject();
        MapMigrations.Steps.Single(s => s.Version == 39).Apply(ground);
        Assert.Equal("""[["EFGHI","GGHII","HIIIJ","IJJJJ"]]""", ground["heights"]!.ToJsonString());

        var map = JsonNode.Parse("""
            {"terrain":[["gggggg","gggggg","gggggg","gggggg"]],"objects":[
                {"kind":"mine","definition":"mine.gold","x":0,"y":0},
                {"kind":"mine","definition":"mine.ore","x":3,"y":1},
                {"kind":"scenery","definition":"scenery.rock.medium","x":0,"y":2},
                {"kind":"scenery","definition":"custom","x":4,"y":3}]}
            """)!.AsObject();
        MapMigrations.Steps.Single(s => s.Version == 52).Apply(map);
        Assert.Equal("""{"kind":"mine","definition":"mine.gold","x":0,"y":0,"compact":true}""", map["objects"]![0]!.ToJsonString());
        Assert.Equal("""{"kind":"mine","definition":"mine.ore","x":3,"y":0}""", map["objects"]![1]!.ToJsonString());
    }

    [Fact]
    public void StartLocksGroundAndCalendarOrder()
    {
        var state = Create("A..B");
        var map = state.Map;
        var at = new MapPosition(1, 0);
        var revision = map.Revision;
        map.SetRoad(at, RoadType.Dirt);
        map.SetRiver(at, RiverType.Clear);
        Assert.Equal(revision + 2, map.Revision);
        var session = Start(state);
        Assert.Throws<InvalidOperationException>(() => map.SetRoad(at, default));
        Assert.Throws<InvalidOperationException>(() => map.SetRiver(at, default));
        Assert.Throws<InvalidOperationException>(() => map.SetCorner(0, 0, 0, 0));
        Assert.Throws<InvalidOperationException>(() => map.SetStartZone(at, Red));
        Assert.Throws<InvalidOperationException>(() => map.SetTerrain(at, TerrainType.Dirt));
        Assert.Equal(["MapEventService", "ProgressionService", "HeroMovementService", "ManaRestoration", "TownCalendar",
            "CaravanService", "EconomyService", "GuardService", "ObjectLifecycleService"], session.CalendarOrder.Select(p => p.GetType().Name));
    }

    [Fact]
    public void VisitEffectsCoverEveryTeachingAndUniqueBuilding()
    {
        foreach (var building in UniqueBuildings.All)
        {
            Assert.Equal(building.Id, BuildingEffects.For(building.Id)!.Id);
        }

        Assert.NotNull(BuildingEffects.For(BuiltInBuildings.WarLodge));
        var guild = BuildingEffects.For(BuiltInBuildings.MageGuild);
        Assert.NotNull(guild);
        foreach (var school in BuildingCatalog.Default.TownTypes)
        {
            Assert.Same(guild, BuildingEffects.For(BuiltInBuildings.SpellSchool(school)));
        }

        Assert.Null(BuildingEffects.For(BuiltInBuildings.TownHall));
    }

    [Fact]
    public void EveryPieceHasAnExplicitProjectionAndForeignSpellBooksStayPrivate()
    {
        foreach (var type in typeof(GameState).Assembly.GetTypes().Where(ViewFields.Projected))
        {
            var keys = ViewFields.Of(type).Select(f => f.Key).ToList();
            Assert.Distinct(keys);
            Assert.DoesNotContain(keys, key => key.Contains("BackingField", StringComparison.Ordinal));
        }

        var hero = Create("A..B").GetHero(A);
        hero.Learn("arcana.magic-arrow");
        Assert.NotEmpty(hero.ForViewer(Blue).Spells);
        Assert.Empty(hero.ForViewer(Red).Spells);
        Assert.Equal(hero.Position, hero.ForViewer(Red).Position);
    }

    [Fact]
    public void FootstepsFadeUntilTheHearingBoundary()
    {
        Assert.Equal(-6f, StepAudio.VolumeDb(0));
        Assert.Equal(-12f, StepAudio.VolumeDb(7));
        Assert.Null(StepAudio.VolumeDb(14));
    }

    [Fact]
    public void TeleportWaitsForAStackThenEmitsOneCommandAtTheDestination()
    {
        var teleport = new KnownSpell(SpellCatalog.Default.Get("arcana.teleport"), 1, 5);
        var battle = TestBattle.Create(attackerCaster: new BattleCaster(0, 1, [teleport], null, 100));
        var own = battle.Add(BattleSide.Attacker, TestBattle.Fixed("Swordsmen", 1), 1, 0, 0);
        battle.Add(BattleSide.Defender, TestBattle.Fixed("Wolves", 1), 10, 20, 0);
        battle.StartWith(own);
        var aiming = new SpellAiming();
        aiming.Arm(teleport, false, own.Id);
        var destination = new CellPosition(5, 5);
        var casts = new List<GameCommand>();
        bool Click(CellPosition cell) => aiming.TryCastAt(battle.State, cell, create => casts.Add(create(Blue)), _ => { });

        Assert.True(Click(destination));
        Assert.False(aiming.SecondAim(battle.State));
        Assert.True(Click(own.Position));
        Assert.True(aiming.SecondAim(battle.State));
        Assert.Empty(casts);
        Assert.True(Click(destination));
        // The stack is centred on the click. Commands take its top-left cell.
        Assert.Equal(new BattleCastCommand(Blue, teleport.Spell.Id, own.Id, new CellPosition(4, 4)), Assert.Single(casts));
        Assert.False(Click(destination));
    }

    [Fact]
    public void CancelClearsCreatureAndTargetState()
    {
        var aiming = new SpellAiming();
        aiming.Arm(new KnownSpell(SpellCatalog.Default.Get("arcana.magic-arrow"), 1, 5), true, 3);
        Assert.True(aiming.CreatureArmed);
        Assert.False(aiming.ArmedSpellIsArea);
        aiming.Disarm();
        Assert.Null(aiming.ArmedSpell);
        Assert.Null(aiming.ArmedFor);
        Assert.Null(aiming.ArmedSpellIsArea);
        Assert.False(aiming.CreatureArmed);
    }
}
