using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class HeroProgressionTests
{
    [Theory]
    [InlineData(HeroClass.Mage, "Magic", "Mage")]
    [InlineData(HeroClass.Warrior, "Might", "Warrior")]
    public void HeroTypeHasAPlayerLabelAndStableDataName(HeroClass type, string label, string data)
    {
        Assert.Equal(label, type.DisplayName());
        Assert.Equal(data, type.ToString());
    }

    [Fact]
    public void SkillGroups_HaveThreeSkills_WorthTenPoints_AndASchoolPerPlayableTown()
    {
        Assert.All(BuiltInSkills.Groups, group =>
        {
            var skills = BuiltInSkills.SkillsOf(group.Id).ToList();
            Assert.Equal(3, skills.Count);
            Assert.Equal(SkillGroup.Points, skills.Sum(s => (int)s.MaxLevel));
        });
        Assert.Equal(6, BuiltInSkills.Groups.Count(g => g.IsMagic));
        Assert.Equal(BuiltInSkills.RageGroup, Assert.Single(BuiltInSkills.Groups, g => g.IsFaction).Id);
        Assert.Equal(13, BuiltInSkills.Groups.Count);
    }

    [Fact]
    public void HeroSkills_AllowSixGroups_AndStopAtTheSkillsMaximum()
    {
        var hero = new Hero(A, "Alpha", Blue, default);
        string[] six = [BuiltInSkills.Melee, BuiltInSkills.Armor, BuiltInSkills.Treasury, BuiltInSkills.Logistics, BuiltInSkills.Tactics, "magic.haven.spells"];
        foreach (var skill in six)
        {
            hero.Skills.Raise(skill);
        }

        Assert.False(hero.Skills.CanRaise("magic.inferno.spells"));
        Assert.True(hero.Skills.CanRaise(BuiltInSkills.Archery)); // a group it already has
        hero.Skills.Set(BuiltInSkills.Pathfinding, SkillLevel.None);
        hero.Skills.Raise(BuiltInSkills.Tactics);
        hero.Skills.Raise(BuiltInSkills.Tactics);
        Assert.False(hero.Skills.CanRaise(BuiltInSkills.Tactics)); // Expert is its top
        Assert.Throws<ArgumentOutOfRangeException>(() => hero.Skills.Set("magic.haven.mastery", SkillLevel.Expert));
    }

    [Fact]
    public void ACampaignHero_MayPreferATierFiveLine_AStandardHeroMayNot()
    {
        // ADR-518: Vharos (campaign) prefers the Azure Dragon; the same hero drawn at random would break the roster.
        var vharos = HeroCatalog.Default.Get(new HeroTypeId("dragon-utopia.vharos"));
        Assert.True(vharos.Campaign);
        Assert.Equal(5, CreatureCatalog.Default.Get(vharos.PreferredCreature).Tier);
        var standard = vharos with { Id = new HeroTypeId("dragon-utopia.vharos-standard"), Campaign = false };

        var problems = new HeroCatalog([vharos, standard]).Check(CreatureCatalog.Default);

        Assert.DoesNotContain(problems, p => p.StartsWith("dragon-utopia.vharos:", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("dragon-utopia.vharos-standard: preferred creature", StringComparison.Ordinal));
    }

    [Fact]
    public void Roster_HasAMageAndAWarriorForEveryTierOneToFourLine()
    {
        var roster = HeroCatalog.Default;

        Assert.Empty(roster.Check(CreatureCatalog.Default));
        Assert.Equal(128, roster.Standard.Count());
        Assert.All(roster.Standard.GroupBy(h => h.Town), town => Assert.Equal(8, town.Count(h => h.Class == HeroClass.Mage)));
        Assert.All(roster.Standard.Where(h => h.Class == HeroClass.Mage),
            mage => Assert.Equal(SkillLevel.Basic, mage.StartingSkills.GetValueOrDefault(BuiltInSkills.IsPrimalFuryTown(mage.Town) ? BuiltInSkills.BloodRage : $"magic.{mage.Town}.spells")));
    }

    [Fact]
    public void FactionGroups_AreOfferedOnlyToHeroesOfTheirTown()
    {
        var orc = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("stronghold.grukk"));
        var human = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("haven.aldric"));
        var random = new GameRandom(5);
        var orcOffers = new HashSet<SkillId>();
        var humanOffers = new HashSet<SkillId>();
        for (var i = 0; i < 300; i++)
        {
            orcOffers.UnionWith(SkillOffers.Generate(orc, TownIds.Stronghold, random));
            humanOffers.UnionWith(SkillOffers.Generate(human, TownIds.Haven, random));
        }

        Assert.Contains(orcOffers, o => o.Value.StartsWith("rage.", StringComparison.Ordinal));
        Assert.DoesNotContain(orcOffers, o => o.Value.StartsWith("adrenaline.", StringComparison.Ordinal) || o.Value.StartsWith("magic.stronghold", StringComparison.Ordinal));
        Assert.DoesNotContain(humanOffers, o => o.Value.StartsWith("rage.", StringComparison.Ordinal) || o.Value.StartsWith("adrenaline.", StringComparison.Ordinal));
    }

    [Fact]
    public void Mana_PoolDailyRegenAndSpellCost_FollowAttunement()
    {
        var hero = new Hero(A, "Alpha", Blue, default) { };
        hero.Raise(PrimaryStat.Knowledge);
        for (var i = 0; i < 10; i++)
        {
            hero.Raise(PrimaryStat.Knowledge); // Knowledge 11
        }

        Assert.Equal(110 + 10, ManaRules.MaxMana(hero)); // + 10 for level 1
        Assert.Equal(2, ManaRules.DailyMana(hero)); // ceil(11 / 10)
        Assert.Equal(120, hero.Mana); // never spent: full

        hero.Skills.Set("magic.academy.attunement", SkillLevel.Master);
        hero.Skills.Set("magic.haven.attunement", SkillLevel.Advanced);
        hero.Skills.Set("magic.sylvan.attunement", SkillLevel.Basic);
        Assert.Equal(120 + 40 + 5, ManaRules.MaxMana(hero));
        Assert.Equal(2 + 4 + 4 + 2, ManaRules.DailyMana(hero));
        Assert.Equal(20 - 2, ManaRules.SpellCost(hero, 20));
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(10, 10)]
    [InlineData(11, 20)]
    [InlineData(25, 30)]
    public void LevelMana_IsTenForEveryStartedTenLevels(int level, int mana) =>
        Assert.Equal(mana, ManaRules.LevelMana(level));

    [Fact]
    public void NecromancySchool_GivesDailyManaButNoCheaperSpells()
    {
        var hero = new Hero(A, "Alpha", Blue, default);
        hero.Skills.Set("magic.necropolis.attunement", SkillLevel.Master);

        Assert.Equal(20, ManaRules.SpellCost(hero, 20));
        Assert.Equal(8, ManaRules.DailyMana(hero)); // Knowledge 0: attunement only
    }

    [Theory]
    [InlineData(TownIds.Academy, SkillLevel.Basic, 10, 1, 0)]
    [InlineData(TownIds.Inferno, SkillLevel.Master, 40, 4, 0)]
    [InlineData(TownIds.Haven, SkillLevel.Expert, 0, 6, 3)]
    [InlineData(TownIds.Necropolis, SkillLevel.Master, 0, 8, 0)]
    [InlineData(TownIds.Sylvan, SkillLevel.Advanced, 10, 4, 0)]
    [InlineData(TownIds.Dungeon, SkillLevel.Master, 20, 8, 0)]
    public void Attunement_MatchesTheTable(string town, SkillLevel level, int max, int daily, int cost) =>
        Assert.Equal(new AttunementBonus(max, daily, cost), ManaRules.Attunement(town, level));

    [Fact]
    public void SpellCost_NeverDropsBelowAQuarterOfTheBase()
    {
        var hero = new Hero(A, "Alpha", Blue, default);
        hero.Skills.Set("magic.haven.attunement", SkillLevel.Master); // −4

        Assert.Equal(2, ManaRules.SpellCost(hero, 5)); // 25 % of 5, rounded up
        Assert.Equal(1, ManaRules.SpellCost(hero, 3));
        Assert.Equal(16, ManaRules.SpellCost(hero, 20));
    }

    [Fact]
    public void HeroTable_RoundTrips_AndReportsBadCells()
    {
        var text = HeroTable.Format(HeroCatalog.Default.All);
        Assert.Equal(HeroCatalog.Default.All.Select(h => (h.Id, h.Figure)), HeroTable.Parse(text).Select(h => (h.Id, h.Figure)));

        const string header = "id,name,town,class,preferred,specialty,skills\n";
        const string row = "x.y,Y,haven,Mage,haven.footman,spell light.heal,";
        Assert.Null(Assert.Single(HeroTable.Parse(header + row)).Figure);
        Assert.StartsWith("Line 2, column 'figure'", Assert.Throws<FormatException>(() =>
            HeroTable.Parse(header.TrimEnd() + ",figure\n" + row + ",unknown")).Message);
        Assert.StartsWith("Line 2, column 'specialty'", Assert.Throws<FormatException>(() =>
            HeroTable.Parse(header + "x.y,Y,haven,Mage,haven.footman,resource gems 2,")).Message);
        Assert.StartsWith("Line 2, column 'skills'", Assert.Throws<FormatException>(() =>
            HeroTable.Parse(header + "x.y,Y,haven,Mage,haven.footman,spell light.heal,tactics.tactics Master")).Message);
    }

    [Fact]
    public void EquipmentFigure_FollowsThePortrait_WhileClassStaysWithTheHero()
    {
        var roster = HeroCatalog.Default;
        var mage = roster.Get("haven.ansel");
        var original = Hero.Create(A, Blue, default, null, mage);
        var changed = Hero.Create(A, Blue, default, null, mage, new HeroSetup { Portrait = "haven.maren" });

        Assert.Equal(HeroFigure.Male, roster.FigureOf(original));
        Assert.Equal(HeroFigure.Female, roster.FigureOf(changed));
        Assert.Equal(HeroClass.Mage, changed.Class);
        Assert.Null(roster.FigureOf(Hero.Create(A, Blue, default, null, null)));
    }

    [Fact]
    public void Offers_RarelyIncludeARivalSchool_AndOnlyRaisableSkills()
    {
        var mage = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("haven.ansel"));
        var random = new GameRandom(11);
        var withRival = 0;
        const int levelUps = 4000;
        for (var i = 0; i < levelUps; i++)
        {
            var offers = SkillOffers.Generate(mage, TownIds.Haven, random);
            Assert.Equal(SkillOffers.OfferCount, offers.Distinct().Count());
            Assert.All(offers, o => Assert.True(mage.Skills.CanRaise(o)));
            withRival += offers.Any(o => o.Value.StartsWith("magic.necropolis", StringComparison.Ordinal)) ? 1 : 0; // Haven's arch-rival
        }

        Assert.InRange(100.0 * withRival / levelUps, 3.5, 6.5);
    }

    [Fact]
    public void LevelUp_AsksTheOwner_RaisesTheChosenSkill_AndAsksAgainForTheNextLevel()
    {
        var state = Create("A..", "..B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 1, 0);
        chest.FixedValues = new ChestValues(0, 2000); // level 3: two choices
        var session = Start(state);
        var hero = state.GetHero(A);

        session.MoveTo(A, chest.VisitPosition);
        session.ResolveChest(TreasureChestReward.Experience);

        var first = Assert.IsType<LevelUpDecision>(state.PendingDecision);
        Assert.Equal(2, first.Level);
        Assert.False(session.Execute(new ChooseSkillCommand(Blue, "no.such-skill")).IsAccepted);
        Assert.True(session.Execute(new ChooseSkillCommand(Blue, first.Options[0])).IsAccepted);
        Assert.Equal(SkillLevel.Basic, hero.Skills.Level(first.Options[0]));

        var second = Assert.IsType<LevelUpDecision>(state.PendingDecision);
        Assert.Equal(3, second.Level);
        session.Execute(new ChooseSkillCommand(Blue, second.Options[0])).ThrowIfRejected();
        Assert.Equal((3, 0), (hero.Level, hero.PendingLevelUps));
        Assert.Null(state.PendingDecision);
    }

    [Fact]
    public void LevelUp_OfAnotherPlayersHero_WaitsForItsTurn()
    {
        var state = Create("A..", ".B.", "..C");
        var bravo = state.GetHero(B);
        bravo.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 100));
        bravo.Experience = 999;
        var session = Start(state);

        Assert.Equal(MoveResult.BattleStarted, session.Step(A, Direction.SouthEast)); // Bravo wins as defender during Blue's turn
        session.AutoResolve();
        Assert.Null(state.Battle);
        Assert.True(bravo.PendingLevelUps > 0);
        Assert.Null(state.PendingDecision);

        session.EndTurn();

        Assert.Equal(B, Assert.IsType<LevelUpDecision>(state.PendingDecision).Hero);
        Assert.Equal(1, bravo.Level);
    }

    [Fact]
    public void ComputerHeroes_LevelUpOnTheirOwn()
    {
        var map = new AdventureMap(4, 1);
        var hero = new Hero(A, "Bot", Blue, new MapPosition(0, 0), DefaultArmy());
        var state = new GameState(map, [new Player(Blue, "Blue", isHuman: false)], [hero]);
        var session = Start(state);

        hero.Experience = ExperienceTable.For(4);
        session.EndTurn(); // its next turn opens with the level-ups due

        Assert.Equal(4, hero.Level);
        Assert.Equal(3, hero.Skills.Levels.Values.Sum(l => (int)l));
        Assert.Null(state.PendingDecision);
    }

    [Fact]
    public void PreferredCreature_AndOffenseDefenseSkills_ChangeDamageAndSpeed()
    {
        var footman = TestBattle.Fixed("haven.footman-test", damage: 10, attack: 10, defense: 10);
        var plain = TestBattle.Create();
        var preferred = new HeroBattleBonuses(0, 0, 0, 0, new HashSet<CreatureId> { footman.Id });
        var skilled = TestBattle.Create(
            attackerBonuses: preferred with { MeleePercent = 20 },
            defenderBonuses: HeroBattleBonuses.None with { DamageTakenReductionPercent = 10, SpeedBonus = 3 });

        int Hit(TestBattle battle, out BattleUnit attacker, out BattleUnit defender)
        {
            attacker = battle.Add(BattleSide.Attacker, footman, 10, 0, 0);
            defender = battle.Add(BattleSide.Defender, footman, 10, 2, 0);
            return DamageCalculator.Damage(battle.State, attacker, defender, new HitModifiers(10, IsRanged: false));
        }

        var baseline = Hit(plain, out _, out _);
        var boosted = Hit(skilled, out var attacker, out var defender);

        // +2 Attack (preferred) = +10 %, then Melee +20 %, then Armor −10 %: 100 → 110 → 132 → 118.
        Assert.Equal(100, baseline);
        Assert.Equal(118, boosted);
        Assert.Equal(footman.Speed + SkillEffects.PreferredSpeed, skilled.State.SpeedOf(attacker));
        Assert.Equal(footman.Speed + 3, skilled.State.SpeedOf(defender));
    }

    [Fact]
    public void Logistics_AndPathfinding_ChangeMovement()
    {
        var state = Create("Ass..", ".....", "....B");
        var hero = state.GetHero(A);
        var before = MovementAllowance.Daily(state, hero);

        hero.Skills.Set(BuiltInSkills.Logistics, SkillLevel.Expert); // +30 %
        Assert.Equal((1500, 1500 * 130 / 100), (before, MovementAllowance.Daily(state, hero)));

        hero.Skills.Set(BuiltInSkills.Pathfinding, SkillLevel.Advanced);  // swamp 200: penalty 100 halved
        var session = Start(state);
        session.Step(A, Direction.East);
        var afterGrass = hero.MovementPoints;
        session.Step(A, Direction.East);
        Assert.Equal(150, afterGrass - hero.MovementPoints);
    }

    [Fact]
    public void HeroIncome_PaysTreasuryProspectingAndResourceSpecialties()
    {
        var hero = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("sylvan.elaith")); // resource gold 350
        hero.Skills.Set(BuiltInSkills.Treasury, SkillLevel.Basic);
        hero.Skills.Set(BuiltInSkills.Prospecting, SkillLevel.Basic);

        Assert.Equal(new ResourceSet(Gold: 600, Lumber: 1, Ore: 1), HeroIncome.Of(hero));
    }

    [Theory]
    [InlineData(SkillLevel.Advanced, 0)]
    [InlineData(SkillLevel.Expert, 50)]
    [InlineData(SkillLevel.Master, 100)]
    public void Treasury_ExpertAndMaster_PayAShareOfTheGoldOnHand(SkillLevel level, int expected)
    {
        var hero = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("haven.maren"));
        hero.Skills.Set(BuiltInSkills.Treasury, level);

        Assert.Equal(new ResourceSet(Gold: expected), HeroIncome.TreasuryInterest(hero, 10_000));
    }

    [Fact]
    public void TreasuryInterest_OnAHugeTreasury_DoesNotWrapAround()
    {
        var hero = Hero.Create(A, Blue, default, null, HeroCatalog.Default.Get("haven.maren"));
        hero.Skills.Set(BuiltInSkills.Treasury, SkillLevel.Master);

        Assert.Equal(new ResourceSet(Gold: 3_000_000), HeroIncome.TreasuryInterest(hero, 300_000_000));
        Assert.Equal(new ResourceSet(Gold: int.MaxValue / 100), HeroIncome.TreasuryInterest(hero, int.MaxValue));
    }

    [Fact]
    public void MapHeroes_KeepTheirRosterType_AndSkills_AndOldTacticsStillLoads()
    {
        var state = BlankScenario.Create(10, 8);
        var editor = new MapEditorSession(state);
        Assert.Equal(EditResult.Ok, editor.Heroes.SetType(A, "inferno.azgaroth"));
        Assert.Equal(EditResult.InvalidValue, editor.Heroes.SetType(A, "inferno.nobody"));

        var restored = TestFormat.RoundTrip(state).GetHero(A);
        Assert.Equal(("inferno.azgaroth", "Azgaroth", HeroClass.Warrior, "inferno.imp"), (restored.Definition, restored.Name, restored.Class, restored.PreferredCreature));
        Assert.Equal(SkillLevel.Basic, restored.Skills.Level(BuiltInSkills.Melee));

        editor.Undo();
        Assert.Null(state.GetHero(A).Definition);

        var v4 = """
            { "formatVersion": 4, "name": "Old", "width": 2, "height": 1, "terrain": [["gg"]],
              "players": [{ "name": "Blue", "isHuman": true }],
              "heroes": [{ "id": 1, "name": "Old", "owner": 0, "x": 0, "y": 0, "tactics": "Advanced" }] }
            """;
        Assert.Equal(SkillLevel.Advanced, TestFormat.Load(v4).GetHero(A).Tactics);
    }

    [Fact]
    public void SkillSpecialty_RaisesItsSkillsEffectByFivePercentPerHeroLevel()
    {
        var state = Create("A..");
        var hero = state.GetHero(A);
        hero.Skills.Set(BuiltInSkills.Melee, SkillLevel.Master); // 30 %
        hero.Skills.Set(BuiltInSkills.Archery, SkillLevel.Expert); // 35 %
        hero.Skills.Set(BuiltInSkills.Logistics, SkillLevel.Expert); // 30 %
        hero.Skills.Set(ManaRules.AttunementSkill(TownIds.Academy), SkillLevel.Basic); // +10 pool, +1 a day
        hero.Level = 10;
        var plainMovement = MovementAllowance.Daily(state, hero);
        var plainMana = ManaRules.MaxMana(hero);

        hero.Specialty = HeroSpecialty.Parse("skill offense.melee");
        Assert.Equal((45, 35), (HeroBattleBonuses.For(hero, state.Creatures).MeleePercent, HeroBattleBonuses.For(hero, state.Creatures).RangedPercent));

        hero.Specialty = HeroSpecialty.Parse("skill pathfinding.logistics"); // 30 % × 1.5 = 45 %
        Assert.Equal(plainMovement * 145 / 130, MovementAllowance.Daily(state, hero));

        hero.Specialty = HeroSpecialty.Parse("skill magic.academy.attunement"); // +15 pool
        Assert.Equal(plainMana + 5, ManaRules.MaxMana(hero));

        hero.Specialty = HeroSpecialty.Parse("resource gold 350");
        Assert.Equal((30, 35), (HeroBattleBonuses.For(hero, state.Creatures).MeleePercent, HeroBattleBonuses.For(hero, state.Creatures).RangedPercent));
    }
}
