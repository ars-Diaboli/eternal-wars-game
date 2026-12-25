using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Magic;
using static EternalWars.Core.Domain.Battles.BattleSide;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// Creature casters with several spells pick one for each cast (ADR-514); the Familiars' magic channel and the Unicorns' blinding attack
/// (ADR-515); the roster's combat roles (ADR-513).
/// </summary>
public class CreatureSpellChoiceTests
{
    private static CreatureDefinition TwoSpells(string id = "caster", int shots = 0) =>
        TestBattle.Fixed(id, 1, health: 100, shots: shots, capabilities:
        [
            new CreatureCapability(CapabilityKind.Caster, 1, "chaos.firebolt"),
            new CreatureCapability(CapabilityKind.Caster, 2, "arcana.magic-arrow"),
        ]);

    private static BattleCaster Caster(int mana, params string[] spells) =>
        new(0, 1, spells.Select(s => new KnownSpell(SpellCatalog.Default.Get(s), 1, SpellCatalog.Default.Get(s).Mana)).ToList(), null, mana);

    // The choice --------------------------------------------------------------------------------

    [Fact]
    public void ACreatureWithSeveralSpells_CastsTheOneNamed_AndKeepsTheOthersCasts()
    {
        var battle = TestBattle.Create();
        var casters = battle.Add(Attacker, TwoSpells(), 10, 0, 0);
        var enemy = battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 1000), 1, 20, 10);
        battle.StartWith(casters);

        Assert.Equal(["arcana.magic-arrow", "chaos.firebolt"], BattleMagic.CreatureSpells(battle.State, casters).Select(k => k.Spell.Id.Value));
        Assert.Null(battle.Engine.CreatureCast(enemy.Id, null, "chaos.firebolt"));

        Assert.Equal((0, 2), (casters.CastsLeft["chaos.firebolt"], casters.CastsLeft["arcana.magic-arrow"]));
        Assert.Contains(battle.Events, e => e is BattleCreatureCast { Spell.Value: "chaos.firebolt", CastsLeft: 0 });
        Assert.Equal(["arcana.magic-arrow"], BattleMagic.CreatureSpells(battle.State, casters).Select(k => k.Spell.Id.Value));

        battle.StartWith(casters);
        Assert.Equal("caster has no cast of Firebolt left.", battle.Engine.CreatureCast(enemy.Id, null, "chaos.firebolt")?.Text);
        Assert.Equal("caster has no spell to cast now.", battle.Engine.CreatureCast(enemy.Id, null, "light.heal")?.Text);
    }

    [Fact]
    public void ACastNamingNoSpell_CastsTheFirstById()
    {
        var battle = TestBattle.Create();
        var casters = battle.Add(Attacker, TwoSpells(), 10, 0, 0);
        var enemy = battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 1000), 1, 20, 10);
        battle.StartWith(casters);

        Assert.Null(battle.Engine.CreatureCast(enemy.Id, null));

        Assert.Contains(battle.Events, e => e is BattleCreatureCast { Spell.Value: "arcana.magic-arrow", CastsLeft: 1 });
    }

    [Fact]
    public void TheCommand_CarriesTheSpell()
    {
        var command = new EternalWars.Core.Domain.Commands.BattleCreatureCastCommand(new PlayerId(0), 3, null, "chaos.firebolt");

        Assert.Equal("chaos.firebolt", command.Spell);
        Assert.Null(new EternalWars.Core.Domain.Commands.BattleCreatureCastCommand(new PlayerId(0)).Spell);
    }

    [Fact]
    public void TheBattleAi_CastsTheSpellThatWorks_WhenTheFirstByIdHasNoAim()
    {
        // Precision (first by id) needs an own shooter, and the caster is the only own stack and shoots not: only Firebolt has an aim.
        var caster = TestBattle.Fixed("caster", 1, health: 100, capabilities:
        [
            new CreatureCapability(CapabilityKind.Caster, 1, "arcana.precision"),
            new CreatureCapability(CapabilityKind.Caster, 1, "chaos.firebolt"),
        ]);
        var battle = TestBattle.Create();
        var casters = battle.Add(Attacker, caster, 20, 0, 0);
        battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 30), 10, 25, 10);
        battle.StartWith(casters);

        BattleAi.Act(battle.State, battle.Engine);

        Assert.Contains(battle.Events, e => e is BattleCreatureCast { Spell.Value: "chaos.firebolt" });
        Assert.Equal(1, casters.CastsLeft["arcana.precision"]);
    }

    [Fact]
    public void TheHoverLine_NamesTheArmedCreatureSpell()
    {
        var battle = TestBattle.Create();
        var casters = battle.Add(Attacker, TwoSpells(), 10, 0, 0);
        battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 1000), 1, 20, 10);
        battle.StartWith(casters);

        var line = BattleHoverLine.OfSpell(battle.State, new CellPosition(20, 10), "chaos.firebolt", creature: true);

        Assert.Equal("Firebolt", line?.Subject);
    }

    // Magic channel -----------------------------------------------------------------------------

    [Fact]
    public void Familiars_ChannelAShareOfTheManaTheEnemyHeroSpends_ToTheirOwnHero()
    {
        var battle = TestBattle.Create(attackerCaster: Caster(10), defenderCaster: Caster(50, "chaos.firebolt"));
        var familiars = battle.Add(Attacker, "inferno.familiar", 5, 0, 0);
        var enemy = battle.Add(Defender, TestBattle.Fixed("enemy", 1, health: 1000), 1, 20, 10);
        battle.StartWith(enemy);
        var cost = SpellCatalog.Default.Get("chaos.firebolt").Mana;

        Assert.Null(battle.Engine.Cast(Defender, "chaos.firebolt", familiars.Id, null));

        Assert.Equal(20, familiars.Creature.CapabilityValue(CapabilityKind.MagicChannel));
        Assert.Equal(10 + (cost * 20 / 100), battle.State.ManaOf(Attacker));
        Assert.Contains(battle.Events, e => e is BattleManaChanneled { To: Attacker } c && c.Unit == familiars.Id && c.Gained == cost * 20 / 100);
    }

    [Fact]
    public void TheChannel_NeedsASpellBook_AndALivingChanneller_AndTheBestDoesNotAddUp()
    {
        var channeller = TestBattle.Fixed("channeller", 1, health: 1000, capabilities: new CreatureCapability(CapabilityKind.MagicChannel, 50));
        var weaker = TestBattle.Fixed("weaker", 1, health: 1000, capabilities: new CreatureCapability(CapabilityKind.MagicChannel, 10));

        var noBook = TestBattle.Create(defenderCaster: Caster(50, "arcana.magic-arrow"));
        var unread = noBook.Add(Attacker, channeller, 1, 0, 0);
        var caster = noBook.Add(Defender, TestBattle.Fixed("enemy", 1), 1, 20, 10);
        noBook.StartWith(caster);
        Assert.Null(noBook.Engine.Cast(Defender, "arcana.magic-arrow", unread.Id, null));
        Assert.DoesNotContain(noBook.Events, e => e is BattleManaChanneled);

        var both = TestBattle.Create(attackerCaster: Caster(0), defenderCaster: Caster(50, "arcana.magic-arrow"));
        var aimed = both.Add(Attacker, channeller, 1, 0, 0);
        both.Add(Attacker, weaker, 1, 0, 10);
        var enemy = both.Add(Defender, TestBattle.Fixed("enemy", 1), 1, 20, 10);
        both.StartWith(enemy);
        var cost = SpellCatalog.Default.Get("arcana.magic-arrow").Mana;
        Assert.Null(both.Engine.Cast(Defender, "arcana.magic-arrow", aimed.Id, null));
        Assert.Equal(cost * 50 / 100, both.State.ManaOf(Attacker));
    }

    // Blinding attack ---------------------------------------------------------------------------

    private static CreatureDefinition Blinder(int percent) =>
        TestBattle.Fixed("blinder", 1, capabilities: new CreatureCapability(CapabilityKind.BlindOnHit, percent));

    [Fact]
    public void ABlindingAttack_BlindsTheTarget_ForTwoRounds()
    {
        var battle = TestBattle.Create();
        var unicorns = battle.Add(Attacker, Blinder(100), 1, 10, 10);
        var target = battle.Add(Defender, TestBattle.Fixed("target", 1, health: 1000), 1, 12, 10);
        battle.StartWith(unicorns);
        var round = battle.State.Round;

        Assert.Null(battle.Engine.Attack(target.Id, null));

        Assert.True(target.Has(SpellStatus.Blind));
        Assert.Contains(battle.Events, e => e is BattleBlindingHit b && b.Unit == unicorns.Id && b.Target == target.Id);
        Assert.Equal(round + 2, target.Spells.Single(s => s.Spell.Value == "shadow.blind").UntilRound); // rank I, no Spell Power
    }

    [Fact]
    public void ABlindingAttack_DoesNotTakeHold_OnAStackUnaffectedByBlind_OrWhenTheRollMisses()
    {
        var battle = TestBattle.Create();
        var unicorns = battle.Add(Attacker, Blinder(100), 1, 10, 10);
        var immune = battle.Add(Defender, TestBattle.Fixed("immune", 1, health: 1000, capabilities: new CreatureCapability(CapabilityKind.SpellImmunity, 0, "blind")), 1, 12, 10);
        battle.StartWith(unicorns);
        Assert.Null(battle.Engine.Attack(immune.Id, null));
        Assert.False(immune.Has(SpellStatus.Blind));

        var never = TestBattle.Create();
        var weak = never.Add(Attacker, Blinder(1), 1, 10, 10);
        var target = never.Add(Defender, TestBattle.Fixed("target", 1, health: 1000), 1, 12, 10);
        var blinded = 0;
        for (var i = 0; i < 20; i++)
        {
            never.StartWith(weak);
            weak.HasRetaliated = false;
            target.HasRetaliated = false;
            Assert.Null(never.Engine.Attack(target.Id, null));
            blinded += target.Has(SpellStatus.Blind) ? 1 : 0;
            target.MutableSpells.Clear();
        }

        Assert.True(blinded < 20);
    }

    // The roster ---------------------------------------------------------------------------------

    [Theory]
    [InlineData("necropolis.wight", 0)]
    [InlineData("necropolis.wraith", 0)]
    [InlineData("conflux.ice-elemental", 0)]
    [InlineData("conflux.fire-elemental", 10)]
    [InlineData("stronghold.orc-berserker", 4)]
    [InlineData("sylvan.arcane-archer", 24)]
    public void TheRoster_ShootsAsTheOwnerSetIt(string creature, int shots)
    {
        var definition = CreatureCatalog.Default.Get(creature);

        Assert.Equal(shots, definition.Shots);
        if (shots == 0)
        {
            Assert.False(definition.Has(CapabilityKind.MeleePenalty) || definition.Has(CapabilityKind.RangedRetaliation));
        }
    }

    [Fact]
    public void TheRoster_ThrowersFightAtFullStrength_AndTheOwnersCastersHaveTheirSpells()
    {
        var catalog = CreatureCatalog.Default;
        foreach (var thrower in new[] { "dungeon.stalker", "stronghold.orc-berserker", "stronghold.centaur-warchief", "swamp-bestiary.lizardman", "inferno.pit-lord" })
        {
            Assert.True(catalog.Get(thrower).IsRanged, thrower);
            Assert.False(catalog.Get(thrower).Has(CapabilityKind.MeleePenalty), thrower);
        }

        Assert.Equal(["light.prayer", "light.resurrection", "light.smite"], catalog.Get("haven.seraph").SpellCasts.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(20, catalog.Get("sylvan.unicorn").CapabilityValue(CapabilityKind.BlindOnHit));
        Assert.True(catalog.Get("inferno.familiar").Has(CapabilityKind.ManaThief));
        Assert.Equal(20, catalog.Get("inferno.familiar").CapabilityValue(CapabilityKind.MagicChannel));
        Assert.All(catalog.All, c => Assert.True(c.Capabilities.Count <= CreatureDefinition.MaxCapabilities, c.Id.Value));
    }

    [Fact]
    public void TheDruids_CastRegrowth_NotCallLightning()
    {
        // ADR-517
        var catalog = CreatureCatalog.Default;

        Assert.Equal(1, catalog.Get("sylvan.druid").SpellCasts["nature.regrowth"]);
        Assert.Equal(2, catalog.Get("sylvan.druid-elder").SpellCasts["nature.regrowth"]);
        Assert.Equal(1, catalog.Get("sylvan.druid-elder").SpellCasts["nature.entangle"]);
        Assert.DoesNotContain(catalog.All, c => c.Id.Value.StartsWith("sylvan.druid", StringComparison.Ordinal) && c.SpellCasts.ContainsKey("nature.call-lightning"));
    }

    /// <summary>
    /// Ten Druids with shots (Regrowth at power 5: 22 health a round), a Unicorn with <paramref name="wound"/> health off its top creature and ten
    /// Footmen across the field (a shot worth their 80 health).
    /// </summary>
    private static (TestBattle Battle, BattleUnit Druids, BattleUnit Unicorn) Druids(int wound)
    {
        var battle = TestBattle.Create();
        var druids = battle.Add(Attacker, "sylvan.druid", 10, 0, 0);
        var unicorn = battle.Add(Attacker, "sylvan.unicorn", 1, 0, 5);
        unicorn.TopHealth -= wound;
        battle.Add(Defender, "haven.footman", 10, 14, 5);
        battle.StartWith(druids);
        return (battle, druids, unicorn);
    }

    [Fact]
    public void TheBattleAi_DruidsWithShots_CastRegrowth_WhenAnAllysWoundIsWorthMoreThanTheirShot()
    {
        // ADR-548: the 22 health it gives back are worth more than the shot at the Footmen.
        var (battle, druids, unicorn) = Druids(wound: 40);
        Assert.True(BattleGrid.CanShootNow(battle.State, druids));

        BattleAi.Act(battle.State, battle.Engine);

        Assert.Contains(battle.Events, e => e is BattleCreatureCast { Spell.Value: "nature.regrowth" } cast && cast.Target == unicorn.Id);
        Assert.DoesNotContain(battle.Events, e => e is BattleUnitAttacked);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void TheBattleAi_DruidsWithShots_Shoot_WhenNoOneIsHurtEnough(int wound)
    {
        // ADR-548: nothing to give back, or 4 health worth less than the shot; a buff is still not cast while there is something to hit (ADR-120).
        var (battle, druids, _) = Druids(wound);

        BattleAi.Act(battle.State, battle.Engine);

        Assert.DoesNotContain(battle.Events, e => e is BattleCreatureCast);
        Assert.Contains(battle.Events, e => e is BattleUnitAttacked { Kind: BattleAttackKind.Ranged } shot && shot.Attacker == druids.Id);
    }

    [Fact]
    public void AHeal_IsWorthTheWoundItGivesBack_UpToOneRoundsRegrowth()
    {
        var (battle, druids, unicorn) = Druids(wound: 40);
        var known = BattleMagic.CreatureSpells(battle.State, druids).Single();
        var worth = (long)unicorn.Creature.FightValue / unicorn.Creature.Health;

        Assert.True(BattleAiCasting.IsHeal(known.Effect!));
        Assert.InRange(BattleAiCasting.HealWorth(battle.State, Attacker, known, unicorn, power: 5), worth * 22, (worth + 1) * 22);
        Assert.Equal(0, BattleAiCasting.HealWorth(battle.State, Defender, known, unicorn, power: 5)); // not the caster's side
        unicorn.TopHealth = unicorn.Creature.Health - 3;
        Assert.InRange(BattleAiCasting.HealWorth(battle.State, Attacker, known, unicorn, power: 5), worth * 3, (worth + 1) * 3);
        Assert.False(BattleAiCasting.IsHeal(SpellCatalog.Default.Get("light.bless").Effect!));
    }

    [Fact]
    public void TheNewCapabilities_NeedAPercentage()
    {
        Assert.Throws<FormatException>(() => new CreatureCapability(CapabilityKind.MagicChannel).Validate(new CreatureId("x")));
        Assert.Throws<FormatException>(() => new CreatureCapability(CapabilityKind.BlindOnHit, 101).Validate(new CreatureId("x")));
        new CreatureCapability(CapabilityKind.BlindOnHit, 20).Validate(new CreatureId("x"));
    }
}
