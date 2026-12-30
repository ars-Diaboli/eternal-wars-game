using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A player's memory of an object carries what the map draws of it (ADR-541): a monster's creature, a town's name, a dwelling's creature, so the
/// map view draws a remembered object, its caption and a monster's figure without reading the live one. Out of sight the memory keeps what was
/// seen; in sight it reads the change.
/// </summary>
public class ObjectLookTests
{
    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog, RefogMargin: 2);

    /// <summary>30 × 9: Blue's hero at (0,4), Red's at (29,4); an object at x 9 is out of Blue's sight from home and in it from (5,4).</summary>
    private static readonly string[] Field =
    [
        .. Enumerable.Range(0, 9).Select(y => y == 4 ? "A" + new string('.', 28) + "B" : new string('.', 30)),
    ];

    private static readonly MapPosition Near = new(5, 4);
    private static readonly MapPosition Home = new(0, 4);

    [Fact]
    public void MapLabels_RequireAnExploredEntranceEvenForAKnownTown()
    {
        var state = Create(Refog, Field);
        var town = AddTown(state, TownIds.Haven, 9, 1, Red);
        var known = KnownObject.Of(town);
        var edge = town.Position.Offset(1, 3);
        state.Fog.MarkExplored(Blue, [edge]);
        Assert.False(state.Fog.IsExplored(Blue, known.VisitPosition));
        Assert.Null(MapCaptions.ForMap(known, state, Blue, enabled: true));
        Assert.Equal(town.Name, MapCaptions.ForMap(known, state, null, enabled: true));

        state.Fog.MarkExplored(Blue, [known.VisitPosition]);
        Assert.False(state.Fog.IsInSight(Blue, known.VisitPosition));
        Assert.Equal(town.Name, MapCaptions.ForMap(known, state, Blue, enabled: true));
        Assert.Null(MapCaptions.ForMap(known, state, Red, enabled: true));
        Assert.Null(MapCaptions.ForMap(known, state, Blue, enabled: false));
    }

    [Theory]
    [InlineData("artifact.minor", "badge-of-courage")]
    [InlineData("artifact.major", "pendant-of-courage")]
    [InlineData("artifact.relic", "eye-of-the-swamp")]
    [InlineData("artifact.minor", null)]
    public void ArtifactLookRetainsOnlyTheResolvedIdentity(string definition, string? identity)
    {
        var pickup = new ArtifactPickup(new MapObjectId(500), MapObjectCatalog.Default.All.Single(d => d.Id == definition),
            Near, identity is null ? (ArtifactId?)null : new ArtifactId(identity));
        var memory = KnownObject.Of(pickup);
        Assert.Equal(identity, memory.Look.Artifact?.Value);
        Assert.Equal(memory.Look, KnownObject.Live(pickup).Look);
        pickup.Artifact = null;
        Assert.Equal(identity, memory.Look.Artifact?.Value);
        Assert.Equal(identity, Assert.IsType<ArtifactPickup>(memory.CreatePlaceholder()).Artifact?.Value);
        Assert.Null(KnownObject.Live(pickup).Look.Artifact);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(int.MaxValue, 3)]
    public void FortificationIsIndependentOfTheCourtyardInMemoryAndEditor(int level, int expected)
    {
        var town = AddTown(Create(Refog, Field), TownIds.Haven, 9, 1, Red);
        town.SetLevel(BuiltInBuildings.Fort, level);
        var seen = KnownObject.Of(town);
        town.SetLevel(BuiltInBuildings.MageGuild, 5);
        town.SetLevel(BuiltInBuildings.TownHall, 4);

        Assert.Equal(expected, seen.Look.FortLevel);
        Assert.Equal(expected, KnownObject.Live(town).Look.FortLevel);
        Assert.Equal(expected, Assert.IsType<Town>(seen.CreatePlaceholder()).Level(BuiltInBuildings.Fort));
    }

    [Fact]
    public void ATownRenamed_OutOfSight_KeepsTheNameItWasSeenWith_AndShowsTheNewOneOnceSeenAgain()
    {
        var state = Create(Refog, Field);
        var town = AddTown(state, TownIds.Haven, 9, 1, Red);
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, Near).Arrived);
        var seen = town.Name;
        Assert.True(session.MoveTo(A, Home).Arrived);
        session.EndTurn();

        session.Execute(new RenameTownCommand(Red, town.Id, "Northwatch")).ThrowIfRejected();

        var known = state.Memory.Get(Blue, town.Id)!;
        Assert.Equal(seen, known.Look.Name);
        Assert.Equal(seen, MapCaptions.Of(known, state.Creatures));
        Assert.Equal(seen, InfoSheets.MapCell(state, Blue, town.Position.Offset(1, 3), detailed: false)!.Title);
        Assert.Equal(seen, MapDescriptions.At(state, Blue, town.Position.Offset(1, 3))!.Name);

        session.EndTurn();
        Assert.True(session.MoveTo(A, Near).Arrived);
        Assert.Equal("Northwatch", MapCaptions.Of(state.Memory.Get(Blue, town.Id)!, state.Creatures));
    }

    [Fact]
    public void ATownRenamedInSight_IsReadAgainAtOnce()
    {
        var state = Create(Refog, Field);
        var town = AddTown(state, TownIds.Haven, 9, 1, Red);
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, Near).Arrived);
        session.EndTurn();
        var changed = new List<KnownObjectsChanged>();
        session.Events.Subscribe<KnownObjectsChanged>(e => changed.Add(e));

        session.Execute(new RenameTownCommand(Red, town.Id, "Northwatch")).ThrowIfRejected();

        Assert.Equal("Northwatch", state.Memory.Get(Blue, town.Id)!.Look.Name);
        Assert.Contains(changed, e => e.Player == Blue && e.Objects.Contains(town.Id));
    }

    [Fact]
    public void ADwellingChanged_OutOfSight_KeepsTheCreatureItWasSeenWith_AndShowsTheNewOneOnceSeenAgain()
    {
        var state = Create(Refog, Field);
        var dwelling = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 9, 3);
        dwelling.Creature = BuiltInCreatures.Footman;
        var session = Start(state, revealAll: false);
        Assert.True(session.MoveTo(A, Near).Arrived);
        Assert.True(session.MoveTo(A, Home).Arrived);

        dwelling.Creature = BuiltInCreatures.Pikeman; // what no rule does in a game: the memory still keeps what was seen
        Assert.Empty(state.Memory.Refresh(state, Blue, [], [], dwelling.Id));
        Assert.Equal("Footman dwelling", MapCaptions.Of(state.Memory.Get(Blue, dwelling.Id)!, state.Creatures));

        session.EndTurn();
        session.EndTurn();
        Assert.True(session.MoveTo(A, Near).Arrived);
        Assert.Equal($"{state.Creatures.Get(BuiltInCreatures.Pikeman).Name} dwelling", MapCaptions.Of(state.Memory.Get(Blue, dwelling.Id)!, state.Creatures));
    }

    [Fact]
    public void AMonstersCount_IsShownOnlyWithoutAViewer_SoItsChangeInSightIsNoNews()
    {
        var state = Create(Refog, Field);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 3, 6);
        (monster.Creature, monster.Count) = (BuiltInCreatures.Footman, 7);
        Start(state, revealAll: false);

        var known = state.Memory.Get(Blue, monster.Id)!;
        Assert.Equal(new ObjectLook(BuiltInCreatures.Footman, null, null, null, false), known.Look);
        Assert.Equal("Footman", MapCaptions.Of(known, state.Creatures));
        Assert.Equal("Footman ×7", MapCaptions.Of(KnownObject.Live(monster), state.Creatures)); // the editor
        Assert.Equal("Footman", MapCaptions.Name(known, state.Creatures));

        monster.Count = 3; // a fight it survived, in Blue's sight
        Assert.Empty(state.Memory.Refresh(state, Blue, [], [], monster.Id));
        Assert.Equal("Footman ×3", MapCaptions.Of(KnownObject.Live(monster), state.Creatures));
    }

    [Fact]
    public void ARandomMonster_IsRememberedAsTheCreatureTheGameDrew()
    {
        var state = Create(Refog, Field);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 3, 6);
        (monster.RandomTier, monster.Count) = (2, 5);
        Assert.Equal("Random monster, tier 2 ×5", MapCaptions.Of(KnownObject.Live(monster), state.Creatures)); // the editor, before the game
        Assert.Equal("Random monster", MapCaptions.Name(KnownObject.Live(monster), state.Creatures));
        monster.RandomTier = 0;
        Assert.Equal("Random monster ×5", MapCaptions.Of(KnownObject.Live(monster), state.Creatures));

        Start(state, revealAll: false);

        var known = state.Memory.Get(Blue, monster.Id)!;
        Assert.Null(monster.RandomTier);
        Assert.Equal(new ObjectLook(monster.Creature, null, null, null, false), known.Look);
        Assert.Equal(state.Creatures.Get(monster.Creature).Name, MapCaptions.Of(known, state.Creatures));
    }

    [Fact]
    public void ARandomTown_IsCaptionedAsOne_InTheEditor()
    {
        var state = Create(Field);
        var town = AddTown(state, TownIds.Haven, 9, 1);
        town.IsRandom = true;

        Assert.Equal($"{town.Name} (random town)", MapCaptions.Of(KnownObject.Live(town), state.Creatures));
        Assert.Equal(town.Name, MapCaptions.Name(KnownObject.Live(town), state.Creatures));
    }

    public static TheoryData<string> Definitions() =>
        [.. MapObjectCatalog.Default.All.GroupBy(d => d.Kind).SelectMany(g => g.Key == MapObjectKind.Scenery ? g.Take(1) : g).Select(d => d.Id)];

    /// <summary>
    /// Every kind's caption from what is known of it is what the map view gave from the live object before ADR-541 (<see cref="LiveCaption"/>),
    /// in the editor (counts shown) and to a player (a placed monster's count left out).
    /// </summary>
    [Theory]
    [MemberData(nameof(Definitions))]
    public void TheCaptionFromWhatIsKnown_IsTheOneTheLiveObjectGave(string definitionId)
    {
        var state = Create(Field);
        var definition = MapObjectCatalog.Default.All.Single(d => d.Id == definitionId);
        var mapObject = MapObjectKinds.Get(definition.Kind).Create(new MapObjectId(500), definition, new MapPosition(9, 1));
        // ADR-587 removes these captions in both views while preserving the inspection title.
        if (definitionId is BuiltInMapObjects.Corpse or BuiltInMapObjects.PandorasBox)
        {
            foreach (var known in new[] { KnownObject.Live(mapObject), KnownObject.Of(mapObject) })
            {
                Assert.Null(MapCaptions.Of(known, state.Creatures));
                Assert.Equal(definition.Name, MapCaptions.Name(known, state.Creatures));
            }

            return;
        }

        switch (mapObject)
        {
            case MonsterGuard monster:
                (monster.Creature, monster.Count) = (BuiltInCreatures.Griffin, 4);
                break;
            case Town town:
                town.Rename("Northwatch");
                break;
            case CreatureDwelling dwelling:
                dwelling.Creature = BuiltInCreatures.Pikeman;
                break;
        }

        Assert.Equal(LiveCaption(state, mapObject, editor: true), MapCaptions.Of(KnownObject.Live(mapObject), state.Creatures));
        Assert.Equal(LiveCaption(state, mapObject, editor: false), MapCaptions.Of(KnownObject.Of(mapObject), state.Creatures));
    }

    /// <summary>The map view's caption as it read the live object before ADR-541, kept here to show the two agree.</summary>
    private static string? LiveCaption(GameState state, MapObject mapObject, bool editor) => mapObject switch
    {
        MonsterGuard { RandomTier: { } tier } monster => (tier == 0 ? "Random monster" : $"Random monster, tier {tier}") + (monster.Count is { } n ? $" ×{n}" : ""),
        MonsterGuard monster => editor && monster.Count is { } count ? $"{CreatureName(state, monster.Creature)} ×{count}" : CreatureName(state, monster.Creature),
        Town { IsRandom: true } town => $"{town.Name} (random town)",
        Town town => town.Name,
        CreatureDwelling dwelling => state.Creatures.TryGet(dwelling.Creature, out var dwelt) ? $"{dwelt.Name} dwelling" : dwelling.Creature.Value,
        Marketplace => "Marketplace",
        ResourceProvider provider => provider.Definition.Name,
        LootSite { Vanishes: false } site => site.Definition.Name,
        BuffSite or TrainingSite or Observatory or HillFort or TownGate or WarMachineFactory or Prison or CreatureBank or DenOfThieves or AstrologersTower or Sanctuary
            or Cartographer or ArtifactMerchant or RefugeeCamp or SacrificialAltar or Sphinx or WitchHut or Shrine or SkillSchool or Obelisk or CombatPlace or PandorasBox or QuestSite
            or Deposit or MagiWindow or MagiEye or KeymasterTent or BorderPost or MapTavern or MapGarrison => mapObject.Definition.Name,
        _ => null,
    };

    private static string CreatureName(GameState state, CreatureId creature) => state.Creatures.TryGet(creature, out var found) ? found.Name : creature.Value;
}
