using EternalWars.Core.Domain.Armies;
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
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class MapReactionsTests
{
    [Theory]
    [InlineData(TerrainType.Snow, RoadType.None, TrailSurface.Snow)]
    [InlineData(TerrainType.Snow, RoadType.Gravel, TrailSurface.Dust)]
    [InlineData(TerrainType.Grass, RoadType.Dirt, TrailSurface.Dust)]
    [InlineData(TerrainType.Sand, RoadType.None, TrailSurface.Dust)]
    [InlineData(TerrainType.Sand, RoadType.Cobblestone, TrailSurface.None)]
    [InlineData(TerrainType.Grass, RoadType.None, TrailSurface.Vegetation)]
    [InlineData(TerrainType.Swamp, RoadType.None, TrailSurface.Vegetation)]
    [InlineData(TerrainType.ShallowWater, RoadType.None, TrailSurface.None)]
    public void TheSurfaceUnderTheRiderDeterminesTheTrace(TerrainType terrain, RoadType road, TrailSurface expected)
    {
        var map = Create("A.B").Map;
        var tile = new MapPosition(1, 0);
        map.SetTerrain(tile, terrain);
        map.SetRoad(tile, road);
        Assert.Equal(expected, MapReactions.Surface(map, tile));
        map.SetRiver(tile, RiverType.Clear);
        Assert.Equal(TrailSurface.None, MapReactions.Surface(map, tile));
    }

    [Fact]
    public void SeeingTheRegionDoesNotMakeAnObserverAParticipant()
    {
        var state = Create("A............B");
        Start(state, revealAll: false);
        var site = new BattleSite(new(1, 0), Red, null);
        Assert.True(state.Fog.IsInSight(Blue, site.Position));
        Assert.False(MapReactions.WitnessedBattle(state, Blue, site));
        Assert.False(MapReactions.WitnessedBattle(state, Red, site));
        Assert.True(MapReactions.WitnessedBattle(state, Blue, site with { Defender = Blue }));
        Assert.True(MapReactions.WitnessedBattle(state, Blue, site with { Attacker = Blue }));
    }

    [Fact]
    public void AStepAcrossTheSightBoundaryDoesNotLeaveATrail()
    {
        var state = Create("A.....B.......");
        var game = Start(state, revealAll: false);
        var hero = state.GetHero(A);
        var from = hero.Position;
        game.Step(A, Direction.East);
        Assert.True(state.CanSee(Red, hero));
        Assert.False(MapReactions.WitnessedStep(state, Red, hero, from, hero.Position));
        Assert.True(MapReactions.WitnessedStep(state, Blue, hero, from, hero.Position));
        from = hero.Position;
        game.Step(A, Direction.East);
        Assert.True(MapReactions.WitnessedStep(state, Red, hero, from, hero.Position));
    }

    [Fact]
    public void CrossingVeilDetectionDoesNotRevealTheHiddenHalfOfAStep()
    {
        var state = Create("A...B");
        var hero = state.GetHero(A);
        hero.AddStatus(new HeroStatus(AdventureMagic.Veil, HeroStatusKind.Veil, 3, StatusExpiry.EndOfWeek));
        var game = Start(state, revealAll: false);
        var hidden = hero.Position;
        Assert.True(state.Fog.IsInSight(Red, hidden));
        Assert.False(state.CanSee(Red, hero));
        game.Step(A, Direction.East);
        var visible = hero.Position;
        Assert.True(state.CanSee(Red, hero));
        Assert.False(MapReactions.WitnessedStep(state, Red, hero, hidden, visible));
        Assert.False(MapReactions.WitnessedStep(state, Red, hero, visible, hidden));
        Assert.True(MapReactions.WitnessedStep(state, Blue, hero, hidden, visible));
        game.Step(A, Direction.East);
        Assert.True(MapReactions.WitnessedStep(state, Red, hero, visible, hero.Position));
    }

    [Fact]
    public void AnIntactNeutralMineStartsWorkOnlyAfterItIsFlagged()
    {
        var state = Create(".........", ".........", ".........", "...A.....", ".........", "........B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 2, 0);
        var game = Start(state);
        var field = new MapSoundscape();
        field.Listen(state, Blue, 0, new(3, 2), System.Numerics.Vector2.UnitX, 1);
        Assert.Empty(field.Voices.ToArray());
        var neutral = state.Memory.Get(Blue, mine.Id)!;
        Assert.True(MapReactions.IdleMine(neutral));
        game.Step(A, Direction.North);
        var claimed = state.Memory.Get(Blue, mine.Id)!;
        Assert.False(MapReactions.IdleMine(claimed));
        Assert.True(MapReactions.MineChanged(neutral, claimed));
        field.Listen(state, Blue, 0, new(3, 2), System.Numerics.Vector2.UnitX, 1);
        Assert.Equal(AmbienceBed.Hammer, Assert.Single(field.Voices.ToArray()).Bed);
    }

    [Fact]
    public void ClearingAMineDistinguishesTheAttackerFromAVisibleBystander()
    {
        var state = Create(".........", ".........", ".........", "...A.....", ".........", "C.......B");
        var mine = Add<Mine>(state, BuiltInMapObjects.AbandonedMineId(ResourceType.Ore), 2, 0);
        state.GetHero(A).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 40));
        var game = Start(state);
        var before = state.Memory.Get(Blue, mine.Id)!;
        var finished = new List<BattleEnded>();
        game.Events.Subscribe<BattleEnded>(finished.Add);
        var from = state.GetHero(A).Position;
        game.Step(A, Direction.North);
        Assert.False(MapReactions.WitnessedStep(state, Red, state.GetHero(A), from, mine.VisitPosition));
        game.AutoResolve();
        var site = Assert.Single(finished).Site;
        Assert.Equal(new BattleSite(mine.VisitPosition, Blue, null), site);
        var after = state.Memory.Get(Blue, mine.Id)!;
        Assert.True(MapReactions.MineChanged(before, after));
        Assert.True(MapReactions.MineChanged(after, after with { Owner = Red }));
        Assert.False(MapReactions.MineChanged(after, after));
        Assert.False(MapReactions.MineChanged(before with { LastSeenDay = 1 }, after));
        Assert.False(MapReactions.MineChanged(after, before));
        Assert.Empty(SiteLighting.For(before.Definition.Id).ToArray());
        Assert.NotEmpty(SiteLighting.For(after.Definition.Id).ToArray());
    }

    private static GameState TownMap() => Create(
        "....................", "....................", "....................",
        "....................", "....................", "....................",
        "....................", "...A...............B");

    [Fact]
    public void ABuildUpdatesTheCourtyardInSightOnly()
    {
        var state = TownMap();
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 5000, Lumber: 20, Ore: 20);
        var game = Start(state, revealAll: false);
        var before = state.Memory.Get(Blue, town.Id)!;
        Assert.Equal(0, before.Look.Courtyard);
        game.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.Blacksmith)).ThrowIfRejected();
        Assert.Equal(1, state.Memory.Get(Blue, town.Id)!.Look.Courtyard);
        Assert.Null(state.Memory.Get(Red, town.Id));
        Assert.Equal(0, before.Look.Courtyard);
    }

    [Fact]
    public void DwellingStockAndWeeklyGrowthDoNotChangeTheCourtyard()
    {
        var state = TownMap();
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetDwelling(BuiltInCreatures.Footman, 1);
        town.SetLevel(BuiltInBuildings.Fort, 3);
        town.SetLevel(BuiltInBuildings.TownHall, 3);
        var before = KnownObject.Of(town);
        Assert.Equal(2, before.Look.Courtyard);
        town.SetAvailable(BuiltInCreatures.Footman, 150);
        Assert.Equal(before, KnownObject.Of(town));
        town.SetLevel(BuiltInBuildings.MageGuild, 5);
        Assert.Equal(3, KnownObject.Of(town).Look.Courtyard);
        // A malformed save may be inspected before the reader rejects its level.
        town.SetLevel(BuiltInBuildings.MageGuild, int.MaxValue);
        Assert.Equal(3, KnownObject.Of(town).Look.Courtyard);
    }
}
