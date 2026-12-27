using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Creature banks (ADR-068): rolled guards that always fight, rewards for the winner, refills after four weeks.</summary>
public class CreatureBankTests
{
    // A 3×2 bank at (2, 0) has its entrance at (3, 1); hero A starts below it.
    private static (GameSession Session, CreatureBank Bank) World(string bank, bool strong = true, ulong seed = 1, int size = 12)
    {
        var rows = Enumerable.Range(0, size).Select(_ => new string('.', size).ToCharArray()).ToArray();
        rows[2][3] = 'A';
        rows[size - 1][0] = 'C';
        rows[size - 1][size - 1] = 'B';
        var state = Create(new GameOptions(Seed: seed), rows.Select(r => new string(r)).ToArray());
        if (strong)
        {
            state.GetHero(A).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 60));
        }

        var created = Add<CreatureBank>(state, bank, 2, 0);
        return (Start(state, revealAll: size <= 12), created);
    }

    [Fact]
    public void TheGuardAndReward_AreRolledFromTheTable_WhenTheGameStarts()
    {
        var (_, churchyard) = World(BuiltInMapObjects.Churchyard);
        Assert.Contains(CreatureBankRules.Tables[BankRule.Churchyard], t => t.Guard.SequenceEqual(churchyard.Guard) && t.Reward == churchyard.Reward && t.Artifact == churchyard.RewardArtifact);

        var mansions = Enumerable.Range(1, 60).Select(s => World(BuiltInMapObjects.Mansion, seed: (ulong)s).Bank).ToList();
        Assert.All(mansions, m => Assert.Contains(m.Guard[0].Count, new[] { 25, 35, 45, 60 }));
        Assert.All(mansions, m => Assert.Equal(ArtifactTier.Major, m.RewardArtifact));
        Assert.Contains(mansions, m => m.Reward == new ResourceSet(Gold: 12000, Crystal: 3, Mercury: 3, Sulfur: 3));
    }

    [Fact]
    public void EveryBank_HasFourRowsOfTwoOrThreeTypesOfOneFaction_PayingAboutHalfTheGuardsWorth()
    {
        var creatures = CreatureCatalog.Default;
        foreach (var (rule, rows) in CreatureBankRules.Tables)
        {
            Assert.Equal(new[] { 30, 30, 30, 10 }, rows.Select(r => r.Weight));
            foreach (var row in rows)
            {
                var types = row.Guard.Select(s => (CreatureId?)s.Creature).Append(row.Upgraded).OfType<CreatureId>().Distinct().ToList();
                Assert.InRange(types.Count, 2, 3);
                if (rule != BankRule.DwarvenTreasury) // the Academy's Dwarves with neutral Thanes since the neutral Dwarf left (ADR-135)
                {
                    Assert.Single(types.Select(c => creatures.Get(c).Town).Distinct());
                }
                var worth = row.Guard.Sum(s => creatures.Get(s.Creature).Cost.Gold * s.Count);
                Assert.InRange(row.Reward.Gold * 100 / worth, 25, 60);
            }
        }

        double Expected(BankRule rule) => CreatureBankRules.Tables[rule].Sum(r => r.Weight * r.Guard.Sum(s => creatures.Get(s.Creature).Cost.Gold * s.Count));
        Assert.All(CreatureBankRules.Tables.Keys.Where(r => r != BankRule.DragonCity), r => Assert.True(Expected(BankRule.DragonCity) > 1.3 * Expected(r), r.ToString()));
    }

    [Fact]
    public void TheDwarvenTreasury_IsGuardedByDwarves()
    {
        var treasuries = Enumerable.Range(1, 30).Select(s => World(BuiltInMapObjects.DwarvenTreasury, seed: (ulong)s).Bank).ToList();

        Assert.All(treasuries, t => Assert.All(t.Guard, s => Assert.Contains(s.Creature.Value, new[] { "academy.dwarf", "academy.dwarf-defender", "neutral.thane" })));
        Assert.Contains(treasuries, t => t.Guard.Any(s => s.Creature == "academy.dwarf-defender"));
    }

    [Fact]
    public void HalfTheTime_AFifthOfTheGuardIsUpgraded()
    {
        var caches = Enumerable.Range(1, 80).Select(s => World(BuiltInMapObjects.ImpCache, seed: (ulong)s).Bank).ToList();
        var upgraded = caches.Where(c => c.Guard.Any(s => s.Creature == "inferno.familiar")).ToList();

        Assert.InRange(upgraded.Count, 25, 55);
        Assert.All(upgraded, c =>
        {
            var familiars = c.Guard.Single(s => s.Creature == "inferno.familiar").Count;
            var imps = c.Guard.Single(s => s.Creature == "inferno.imp").Count;
            Assert.Equal(familiars * 5, familiars + imps);
        });
    }

    [Fact]
    public void BeatingTheGuard_PaysTheWinner_AndLeavesTheBankEmpty()
    {
        var (session, bank) = World(BuiltInMapObjects.Churchyard);
        var state = session.State;
        var gold = state.GetPlayer(Blue).Resources.Gold;
        var (reward, tier) = (bank.Reward.Gold, bank.RewardArtifact);
        var plundered = new List<CreatureBankPlundered>();
        session.Events.Subscribe<CreatureBankPlundered>(plundered.Add);

        session.Step(A, Direction.North);
        Assert.Equal(BattlePhase.Fighting, state.Battle!.Phase);
        session.AutoResolve();

        Assert.Equal(gold + reward, state.GetPlayer(Blue).Resources.Gold);
        var artifact = Assert.Single(state.GetHero(A).Artifacts.Backpack);
        Assert.Equal(tier, state.Artifacts.Get(artifact).Tier);
        Assert.Equal(artifact, Assert.Single(plundered).Artifact);
        Assert.False(bank.IsGuarded);
        Assert.Equal(GameDate.First, bank.PlunderedOn);

        session.TakeLevelUps(); // the battle's experience
        var morale = state.GetHero(A).TotalMorale;
        session.Visit(A, bank); // a later visit: no fight, and the Churchyard's morale penalty
        Assert.Null(state.Battle);
        Assert.Equal(morale + CreatureBankRules.ChurchyardMorale, state.GetHero(A).TotalMorale);
    }

    [Fact]
    public void BankBattles_UseTheDefaultWidth_AndSkipDeployment_EvenWithTactics()
    {
        var (session, _) = World(BuiltInMapObjects.NagaBank);
        session.State.GetHero(A).Tactics = SkillLevel.Expert;

        session.Step(A, Direction.North);

        Assert.Equal(BattlePhase.Fighting, session.State.Battle!.Phase);
        Assert.Equal(BattleState.DefaultWidth, session.State.Battle.Width);
    }

    [Fact]
    public void ALostOrFledBattle_LeavesTheGuardWhole()
    {
        var (session, bank) = World(BuiltInMapObjects.MedusaStores, strong: false);
        var guard = bank.Guard.ToList();

        session.Step(A, Direction.North);
        session.Execute(new BattleRetreatCommand(Blue)).ThrowIfRejected();

        Assert.Null(session.State.Battle);
        Assert.Equal(guard, bank.Guard);
        Assert.True(bank.IsGuarded);
    }

    [Fact]
    public void APlunderedBank_FillsAgainFourWeeksLater_WithANewRoll()
    {
        var (session, bank) = World(BuiltInMapObjects.ImpCache);
        session.Step(A, Direction.North);
        session.AutoResolve();
        Assert.False(bank.IsGuarded);
        var refilled = new List<CreatureBankRefilled>();
        session.Events.Subscribe<CreatureBankRefilled>(refilled.Add);

        void EndTurns(int untilDay)
        {
            while (session.State.Date.AbsoluteDay < untilDay)
            {
                // Beating the imps brought level-ups to choose first.
                while (session.State.PendingDecision is EternalWars.Core.Domain.Decisions.LevelUpDecision levelUp)
                {
                    session.Execute(new ChooseSkillCommand(session.State.CurrentPlayer.Id, levelUp.Options[0])).ThrowIfRejected();
                }

                session.EndTurn();
            }
        }

        EndTurns(28);
        Assert.False(bank.IsGuarded);
        EndTurns(29);

        Assert.True(bank.IsGuarded);
        Assert.Single(refilled);
        Assert.Null(bank.PlunderedOn);
        Assert.NotEqual(ResourceSet.Empty, bank.Reward);
    }

    [Fact]
    public void TheRuins_RevealTheirSurroundings_OnEveryVisit()
    {
        var (session, ruins) = World(BuiltInMapObjects.Crypt, size: 40);
        var state = session.State;
        Assert.Equal(3, ruins.Guard.Count); // skeletons, wights, liches (ADR-112)
        Assert.False(state.Fog.IsExplored(Blue, new MapPosition(14, 1)));

        session.Step(A, Direction.North);

        Assert.True(state.Fog.IsExplored(Blue, new MapPosition(14, 1)));
        Assert.False(state.Fog.IsExplored(Blue, new MapPosition(20, 1)));
    }

    [Fact]
    public void AHeroWithoutAnArmy_CannotEnter()
    {
        var (session, _) = World(BuiltInMapObjects.Mansion, strong: false);
        var hero = session.State.GetHero(A);
        hero.Army.Set(0, null);

        Assert.Equal(MoveResult.NoArmy, session.Step(A, Direction.North));
    }

    [Fact]
    public void Banks_AreInTheMapFormat_WithoutTheirRoll()
    {
        var editor = TestEditor.Blank(12, 8);
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.DwarvenTreasury, new(2, 2), out var id));

        var json = TestFormat.Save(editor.Scenario);
        var restored = TestFormat.Load(json);

        Assert.True(MapDocument.CurrentFormatVersion >= 20);
        Assert.Contains("\"kind\": \"bank\"", json, StringComparison.Ordinal);
        var bank = Assert.IsType<CreatureBank>(restored.GetObject(id));
        Assert.Empty(bank.Guard);
        Assert.DoesNotContain(MapValidator.Validate(editor.Scenario), i => i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void TheAi_PlundersABankItCanBeat()
    {
        var (session, bank) = World(BuiltInMapObjects.ImpCache);

        var ai = new AdventureAi(session, controlHumanSlots: true);
        ai.PlayTurn();

        Assert.False(bank.IsGuarded);
        Assert.Equal(0, ai.Refused);
    }

    // The second catalogue's banks (ADR-082) ------------------------------------------------------------

    [Theory]
    [InlineData(BuiltInMapObjects.Ruins, "stronghold.orc")]
    [InlineData(BuiltInMapObjects.Lair, "dungeon.spectator")]
    [InlineData(BuiltInMapObjects.Keep, "haven.pikeman")]
    [InlineData(BuiltInMapObjects.Hideout, "neutral.bandit")]
    [InlineData(BuiltInMapObjects.ForestGlen, "neutral.wolf")]
    [InlineData(BuiltInMapObjects.DragonCity, "dragon-utopia.black-dragon")]
    public void TheNewBanks_AreGuardedByTheirCreatures(string definition, string creature)
    {
        var state = Create("........", "........", "...A....", ".......B");
        var bank = Add<CreatureBank>(state, definition, 2, 0);
        Start(state);

        Assert.True(bank.IsGuarded);
        Assert.Contains(bank.Guard, s => s.Creature == creature);
        Assert.False(bank.Reward.IsEmpty);
    }

    [Fact]
    public void DragonCity_PaysARelicAndMajorArtifacts()
    {
        var state = Create("........", "........", "........", "...A....", ".......B");
        state.GetHero(A).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 80));
        var city = Add<CreatureBank>(state, BuiltInMapObjects.DragonCity, 2, 0);
        var session = Start(state);
        var majors = city.MoreArtifacts.Count;
        Assert.Equal(ArtifactTier.Relic, city.RewardArtifact);
        Assert.InRange(majors, 1, 3);

        session.Step(A, Direction.North);
        session.AutoResolve();

        Assert.False(city.IsGuarded);
        var hero = state.GetHero(A);
        Assert.Equal(1 + majors, hero.Artifacts.AllWorn.Count() + hero.Artifacts.Backpack.Count);
    }
}
