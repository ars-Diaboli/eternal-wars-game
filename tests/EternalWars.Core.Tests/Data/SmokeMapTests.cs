using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Data;

/// <summary>The maps under <c>tools/smoke/</c> load, and do what the scripted input of <c>tools/smoke-godot.ps1</c> expects.</summary>
public class SmokeMapTests
{
    [Fact]
    public void BattleMap_FirstStepEastStartsAFightTheHumanCommands()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("battle.ewmap.json"))));
        session.Start();

        session.Step(new HeroId(1), Direction.East);

        Assert.Equal(BattlePhase.Fighting, session.State.Battle?.Phase);
        Assert.NotNull(session.Battles.Commander(BattleSide.Attacker));
    }

    [Fact]
    public void SiegeMap_FirstStepNorthStartsASiegeOfTheCastleWithTheBallista()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("siege.ewmap.json"))));
        session.Start();

        session.Step(new HeroId(1), Direction.North);

        var battle = session.State.Battle;
        Assert.Equal(BattlePhase.Fighting, battle?.Phase);
        Assert.NotNull(battle!.Siege);
        Assert.Contains(battle.Siege!.Structures, s => s.Kind == SiegeStructureKind.Keep);
        Assert.Contains(battle.Siege.Structures, s => s.Kind == SiegeStructureKind.Tower);
        Assert.Contains(battle.LivingUnits, u => u.Side == BattleSide.Attacker && u.Machine is not null);
    }

    [Fact]
    public void TownsMap_FirstStepNorthVisitsTheOwnTownWhoseGarrisonTheHeroCanEnter()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("towns.ewmap.json"))));
        session.Start();

        session.Step(new HeroId(1), Direction.North);

        var town = session.State.ObjectsOf<Town>().Single(t => t.Name == "Castlebridge");
        Assert.Equal(new HeroId(1), TownRules.VisitingHero(session.State, town)?.Id);
        Assert.Null(TownRules.CheckEnterGarrison(session.State, town));
    }

    [Fact]
    public void CaravanMap_FirstStepNorthVisitsADwelling_AndTheTownCanHireFromTheOwnedOneByCaravan()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("caravan.ewmap.json"))));
        session.Start();

        session.Step(new HeroId(1), Direction.North);

        var visited = session.State.ObjectsOf<CreatureDwelling>().Single(d => d.Creature == "haven.pikeman");
        Assert.Equal(session.State.CurrentPlayer.Id, visited.Owner);
        var town = session.State.ObjectsOf<Town>().Single();
        var owned = session.State.ObjectsOf<CreatureDwelling>().Single(d => d.Creature == "haven.footman");
        Assert.Contains(owned, CaravanRules.Dwellings(session.State, town));
        Assert.Null(CaravanRules.CheckOrder(session.State, town, owned, owned.Available!.Value));
    }

    [Fact]
    public void QuestsMap_TwoStepsNorthEnterTheSeersHut_WhoseFirstStageAsksToComplete_ThenShowsTheNext()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("quests.ewmap.json"))));
        session.Start();
        Assert.Equal(3, session.State.ObjectsOf<QuestSite>().Count());

        session.Step(new HeroId(1), Direction.North);
        session.Step(new HeroId(1), Direction.North);
        var question = Assert.IsType<MapEventDecision>(session.State.PendingDecision);
        Assert.Equal(["Complete", "Not now"], question.Answers);
        session.Execute(new AnswerMapEventCommand(session.State.CurrentPlayer.Id, 0)).ThrowIfRejected();

        Assert.Equal("Come back when you have reached level 30.", Assert.IsType<MapEventDecision>(session.State.PendingDecision).Text);
        Assert.Single(session.State.MapEvents.QuestLog(session.State.CurrentPlayer.Id));
    }

    [Fact]
    public void ConnectionsTemplate_GeneratesEveryV7ConnectionObject()
    {
        var template = TemplateSerializer.Load(SmokeMap("connections.ewtemplate.json"));
        Assert.DoesNotContain(TemplateValidator.Validate(template), i => i.Severity == IssueSeverity.Error);

        // Check the map selected for the smoke run, including its normal fairness retries.
        var map = MapGenerator.GenerateBest(template, 72, 1).Map;

        Assert.Empty(map.Problems);
        Assert.Single(map.Objects.OfType<MapGarrison>());
        Assert.Equal(2, map.Objects.OfType<BorderPost>().Count());
        Assert.Equal(2, map.Objects.OfType<KeymasterTent>().Count());
        Assert.Equal(2, map.Objects.Count(o => o.Definition.Id == BuiltInMapObjects.TwoWayMonolith));
    }

    [Fact]
    public void UniqueBuildingsMap_TheNecropolisTownCanTransform_AndTheGroveAndStablesGiveTheirBonusOnTheFirstStep()
    {
        var session = Started("unique-buildings.ewmap.json");
        var grimhollow = session.State.ObjectsOf<Town>().Single(t => t.Name == "Grimhollow");
        Assert.Null(UndeadTransformer.CheckTown(grimhollow));
        Assert.Null(UndeadTransformer.Of(session.State, grimhollow, "haven.pikeman", 12).Refusal);

        session.Step(new HeroId(2), Direction.North);
        Assert.True(session.State.GetHero(new HeroId(2)).Experience >= UniqueBuildings.ExperienceBonus);
        var levelUp = Assert.IsType<LevelUpDecision>(session.State.PendingDecision);
        session.Execute(new ChooseSkillCommand(session.State.CurrentPlayer.Id, levelUp.Options[0])).ThrowIfRejected();
        var before = session.State.GetHero(new HeroId(3)).MovementPoints;
        session.Step(new HeroId(3), Direction.North);
        Assert.True(session.State.GetHero(new HeroId(3)).MovementPoints > before);
    }

    [Fact]
    public void SitesMap_EachHeroStepsNorthOntoItsSite()
    {
        var session = Started("sites.ewmap.json");

        session.Step(new HeroId(1), Direction.North);
        Assert.NotEmpty(SkillSchoolRules.LessonsOf(session.State.ObjectsOf<SkillSchool>().Single(s => s.TeachesMagic), new HeroId(1)));
        session.Step(new HeroId(3), Direction.North);
        Assert.IsType<TrainingDecision>(session.State.PendingDecision);
    }

    [Fact]
    public void GrailMap_TheObeliskIsNorthOfObelisa_AndDigbyStandsOnTheGrail_TwoStepsFromTheTown()
    {
        var session = Started("grail.ewmap.json");

        session.Step(new HeroId(1), Direction.North);
        Assert.Equal(1, GrailRules.Puzzle(session.State, session.State.CurrentPlayer.Id)!.Visited);
        session.Execute(new DigCommand(session.State.CurrentPlayer.Id, new HeroId(2))).ThrowIfRejected();
        Assert.True(session.State.Grail.IsFound);
    }

    [Fact]
    public void MagicMap_MagusVisitsTheGuildNorth_AndAttacksTheComputerMageSouth()
    {
        var session = Started("magic.ewmap.json");
        var magus = session.State.GetHero(new HeroId(1));
        Assert.True(magus.HasSpellBook);
        Assert.False(session.State.GetHero(new HeroId(2)).HasSpellBook);

        session.Step(new HeroId(1), Direction.North);
        Assert.Equal(new HeroId(1), TownRules.VisitingHero(session.State, session.State.ObjectsOf<Town>().Single(t => t.Name == "Castlebridge"))?.Id);
    }

    [Fact]
    public void NecromancyMap_FirstStepEastAsksTheBattleWidth_WithDeathAttunementAndAllThreeMachines()
    {
        var session = Started("necromancy.ewmap.json");
        var hero = session.State.GetHero(new HeroId(1));
        Assert.NotEqual(Core.Domain.Heroes.SkillLevel.None, hero.SkillLevelOf(NecromancyRules.Skill));
        Assert.Equal(3, hero.WarMachines.Count);

        session.Step(new HeroId(1), Direction.East);
        Assert.IsType<BattleDecision>(session.State.PendingDecision); // Advanced Tactics picks the width; the 50 wolves do not offer to join
    }

    [Fact]
    public void SiegeMagicMap_FirstStepNorthStartsASiege_WhereTheHeroCanCastEarthquake()
    {
        var session = Started("siege-magic.ewmap.json");

        session.Step(new HeroId(1), Direction.North);

        var battle = session.State.Battle!;
        Assert.NotNull(battle.Siege);
        Assert.Contains(battle.Participant(BattleSide.Attacker).Caster!.Spells, s => s.Spell.Id == "nature.earthquake");
    }

    [Fact]
    public void SpellsMap_HasWhatTheChecksOfADR235Need()
    {
        var blue = new PlayerId(0);
        var session = Started("spells.ewmap.json");

        // Pyro: the town north raises Meteor Shower to rank III (rubble); two steps south the wolves attack.
        session.Step(new HeroId(1), Direction.North);
        Assert.Equal(3, Core.Domain.Magic.AdventureMagic.RankOf(session.State, session.State.GetHero(new HeroId(1)), "chaos.meteor-shower"));
        session.Step(new HeroId(1), Direction.South);
        session.Step(new HeroId(1), Direction.South);
        Assert.NotNull(session.State.Battle);
        session.Execute(new AutoResolveBattleCommand(blue)).ThrowIfRejected();

        // Seer: Grave Whisper, Ledger of Ages, and Eavesdrop on the Red town north.
        foreach (var (spell, target) in new (string, MapPosition?)[] { ("death.grave-whisper", null), ("death.ledger-of-ages", null), ("shadow.eavesdrop", new MapPosition(15, 6)) })
        {
            session.Execute(new CastAdventureSpellCommand(blue, new HeroId(2), spell, target)).ThrowIfRejected();
        }

        // Digger digs a hole; Medic steps east onto the computer's mage, whose book has a buff, a curse and a revive.
        session.Execute(new DigCommand(blue, new HeroId(4))).ThrowIfRejected();
        var warlock = session.State.GetHero(new HeroId(5));
        Assert.Contains("light.bless", warlock.Spells.Keys);
        Assert.Contains("arcana.slow", warlock.Spells.Keys);
        Assert.Contains("light.resurrection", warlock.Spells.Keys);
        session.Step(new HeroId(3), Direction.East);
        Assert.Equal(new HeroId(5), session.State.Battle!.Defender.Hero);
    }

    private static GameSession Started(string map)
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap(map))));
        session.Start();
        return session;
    }

    [Fact]
    public void ArenaMap_AgainstTheComputer_DayTwoOpensTheBattleAtTheCombatPlace_AndItsWinnerWins()
    {
        var session = new GameSession(MapConverter.ToGameState(MapSerializer.Load(SmokeMap("arena.ewmap.json"))));
        session.Start();
        var state = session.State;
        var place = Assert.Single(state.ObjectsOf<CombatPlace>());

        Assert.True(state.Rules.Arena);
        session.Execute(new EndTurnCommand(new PlayerId(0))).ThrowIfRejected();
        new EternalWars.Core.Domain.AI.AdventureAi(session).PlayTurns(limit: 1); // Red prepares and ends day 1

        Assert.Equal(2, state.Date.AbsoluteDay);
        Assert.NotNull(state.Battle);
        Assert.Equal(place.Id, state.DecidingBattle!.CombatPlace);
        Assert.Matches(@"^Orrin \(Blue\) attacked \w+ \(Red\)\.$", state.DecidingBattle.Summary?.Text); // the AI may have hired a stronger hero on day 1
        Assert.Equal(place.AttackCell, state.GetHero(new HeroId(1)).Position);
        Assert.NotNull(session.Battles.Commander(BattleSide.Attacker)); // the human fights it by hand

        session.Execute(new AutoResolveBattleCommand(new PlayerId(0))).ThrowIfRejected();

        Assert.True(state.IsOver);
        Assert.Single(state.Outcome!.Winners);
        Assert.False(ScoreRules.IsRanked(state));
    }

    [Fact]
    public void ArenaMap_HotSeat_TheSetupMakesBothPlayersPeople()
    {
        var state = MapConverter.ToGameState(MapSerializer.Load(SmokeMap("arena.ewmap.json")));

        state.Setup.AssignControllers(new Dictionary<PlayerId, bool> { [new PlayerId(1)] = true });

        Assert.All(state.Players, p => Assert.True(p.IsHuman));
        Assert.Throws<InvalidOperationException>(() =>
            state.Setup.AssignControllers(new Dictionary<PlayerId, bool> { [new PlayerId(0)] = false, [new PlayerId(1)] = false }));
        Assert.Throws<InvalidOperationException>(() => state.Setup.AssignControllers(new Dictionary<PlayerId, bool> { [new PlayerId(5)] = true }));
        new GameSession(state).Start();
        Assert.Throws<InvalidOperationException>(() => state.Setup.AssignControllers(new Dictionary<PlayerId, bool> { [new PlayerId(1)] = false }));
    }

    [Fact]
    public void ArenaMap_PassesTheValidator_ThePlayersCannotMeetOnDayOne()
    {
        var state = MapConverter.ToGameState(MapSerializer.Load(SmokeMap("arena.ewmap.json")));

        Assert.DoesNotContain(MapValidator.Validate(state).Select(i => i.Message), m =>
            m.Contains("combat place", StringComparison.Ordinal) || m.Contains("meet on day 1", StringComparison.Ordinal) || m.Contains("after day 1", StringComparison.Ordinal));
        Assert.DoesNotContain(MapValidator.Validate(state), i => i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void FlagsMap_OneStepNorthChangesTheSawmillFromTheWindmillsArmsToTheDwellings()
    {
        var session = Started("flags.ewmap.json");
        var state = session.State;
        var arms = new Core.Domain.Presentation.MapHeraldry(state);
        var player = state.CurrentPlayer.Id;
        var sawmill = new MapObjectId(3);
        var red = state.Memory.Get(player, sawmill)!;
        Assert.Equal(TownIds.Inferno, arms.Charge(red)?.Value);
        Assert.Equal(arms.Charge(red), arms.Charge(state.Memory.Get(player, new(5))!));

        session.Step(new HeroId(1), Direction.North);

        var blue = state.Memory.Get(player, sawmill)!;
        Assert.Equal(TownIds.Haven, arms.Charge(blue)?.Value);
        Assert.Equal(arms.Charge(blue), arms.Charge(state.Memory.Get(player, new(4))!));
    }

    [Fact]
    public void FogMemoryMap_UnderRefog_AMonsterRedBeatsOutOfBluesSight_StillStandsOnBluesMap()
    {
        // The game-fog-memory scenario (ADR-541): Orrin five steps east and back, Sandro eight west into the imps, quick combat, Blue's turn.
        var state = MapConverter.ToGameState(MapSerializer.Load(SmokeMap("fog-memory.ewmap.json")), options: new GameOptions(FogMode.ShroudWithRefog));
        var session = new GameSession(state);
        session.Start();
        var (blue, orrin, sandro) = (state.Players[0].Id, new HeroId(1), new HeroId(2));
        var monster = state.ObjectsOf<MonsterGuard>().Single();

        Walk(orrin, Direction.East, 5);
        Assert.NotNull(state.Memory.Get(blue, monster.Id));
        Walk(orrin, Direction.West, 5);
        Assert.DoesNotContain(monster.OccupiedCells(), c => state.Fog.IsInSight(blue, c.Position));
        session.EndTurn();
        Walk(sandro, Direction.West, 7);
        Assert.Equal(Core.Domain.Heroes.MoveResult.GuardEncountered, session.Step(sandro, Direction.West)); // the eighth step, beside the imps
        Assert.Equal(BattlePhase.Fighting, state.Battle?.Phase);
        session.AutoResolve();
        session.TakeLevelUps();
        Assert.Null(state.FindObject(monster.Id));
        session.EndTurn();

        Assert.Equal(blue, state.CurrentPlayer.Id);
        var known = state.Memory.Get(blue, monster.Id)!;
        Assert.Equal(state.Creatures.Get(monster.Creature).Name, Core.Domain.Presentation.MapCaptions.Of(known, state.Creatures));
        Assert.Equal(monster.Creature, known.Look.Creature);

        void Walk(HeroId hero, Direction direction, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                Assert.Equal(Core.Domain.Heroes.MoveResult.Moved, session.Step(hero, direction));
            }
        }
    }

    private static string SmokeMap(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found."), "tools", "smoke", name);
    }
}
