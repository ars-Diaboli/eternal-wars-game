using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>
/// Damage (ADR-110, ADR-123, ADR-151): every hit of the damage plan (the stacks in reach, then splash and chain hits) is dealt in order; a stack that
/// lives takes the spell's lasting effect, then may be stunned; a drain then heals the picked own stack. Its value is the creature value of the hit
/// points it takes off enemy stacks (and of its lasting effect on them), less that of own stacks.
/// </summary>
internal sealed class DamageHandler : SpellEffectHandler
{
    public override SpellEffectKind Kind => SpellEffectKind.Damage;

    public override bool HitsMachines => true;

    public override bool IsHostile(SpellEffect effect) => true;

    /// <summary>A drain (ADR-151) is aimed a second time, at the own stack it heals.</summary>
    public override SpellSecondAim SecondAim(SpellEffect effect) => effect.DrainPercent > 0 ? SpellSecondAim.Stack : SpellSecondAim.None;

    /// <summary>A drain's drinker, when one is named, is a living own creature stack not in Stasis (ADR-151).</summary>
    public override KeyedLine? SecondRefusal(CastContext cast, BattleUnit unit) =>
        cast.Effect.DrainPercent > 0 && cast.Second is { } healed
            ? cast.Battle.FindUnit(healed) is { IsAlive: true, IsMachine: false } drinker && drinker.Side == cast.Side && !drinker.Has(SpellStatus.Stasis)
                ? null
                : KeyedLine.Of("refusal.cast.heals-own", ("spell", cast.Known.Spell.Name))
            : null;

    /// <summary>
    /// The own stack the AI has a drain (ADR-151) heal: the one it does most for, with what that is worth (the creature value of the health it
    /// gives back); null when none gains.
    /// </summary>
    public override (int Id, long Worth)? ChooseSecond(BattleState battle, BattleSide side, KnownSpell known, int? target)
    {
        var effect = known.Effect!;
        if (effect.DrainPercent <= 0 || target is null)
        {
            return null;
        }

        var dealt = BattleMagic.DamagePlan(battle, side, known, target, null).Where(h => h.Unit.Side != side).Sum(h => (long)Math.Min(h.Damage, h.Unit.TotalHealth));
        var health = BattleMagic.Drained(effect, dealt);
        return battle.LivingArmyOf(side).Where(u => !u.Has(SpellStatus.Stasis))
            .Select(u => (u.Id, Worth: BattleMagic.DrainHeals(effect, u, health) * u.Creature.FightValue / u.Creature.Health))
            .Where(d => d.Worth > 0)
            .OrderByDescending(d => d.Worth).ThenBy(d => d.Id)
            .Select(d => ((int Id, long Worth)?)d)
            .FirstOrDefault();
    }

    public override void Apply(CastContext cast, BattleSpellResolver resolver) =>
        resolver.OnReach(cast, _ =>
        {
            var (battle, effect, spellId) = (cast.Battle, cast.Effect, cast.Known.Spell.Id);

            // Splash and chain hits come after the stacks in reach (ADR-123); every damage is worked out before it is dealt.
            long dealt = 0;
            foreach (var (unit, damage) in BattleMagic.DamagePlan(battle, cast.Side, cast.Known, cast.Target, cast.Cell, cast.CreaturePower))
            {
                dealt += Math.Min(damage, unit.TotalHealth);
                resolver.Wounds.SpellDamage(unit, spellId, damage);
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (!effect.Modifiers.IsEmpty)
                {
                    EnchantHandler.Enchant(cast, resolver, unit, martyr: null);
                }

                if (effect.StunPercent > 0 && battle.Random.Next(100) < effect.StunPercent)
                {
                    unit.LosesNextAction = true;
                    resolver.Events.Publish(new BattleUnitStunned(unit.Id, spellId));
                }
            }

            if (effect.DrainPercent > 0 && cast.Second is { } healed && battle.GetUnit(healed) is { IsAlive: true } drinker)
            {
                Drain(cast, resolver, drinker, BattleMagic.Drained(effect, dealt));
            }

            if (effect.Rubble && cast.Cell is { } centre)
            {
                Rubble(cast, resolver, centre);
            }
        });

    /// <summary>Meteor Shower III (ADR-177): once the damage is dealt, the area's free cells become one-cell rubble for the rest of the battle.</summary>
    private static void Rubble(CastContext cast, BattleSpellResolver resolver, CellPosition centre)
    {
        var battle = cast.Battle;
        var rubble = BattleMagic.RubbleCells(battle, cast.Effect, centre)
            .Select((cell, i) => new BattleObstacle(battle.Obstacles.Count + 1 + i, cell, ObstacleClass.Rubble))
            .ToList();
        if (rubble.Count == 0)
        {
            return;
        }

        battle.MutableObstacles.AddRange(rubble);
        resolver.Events.Publish(new BattleRubbleFell(cast.Known.Spell.Id, rubble));
    }

    public override long Value(CastContext cast) =>
        BattleMagic.DamagePlan(cast.Battle, cast.Side, cast.Known, cast.Target, cast.Cell, cast.CreaturePower)
            .Sum(h => (h.Unit.Side == cast.Side ? -1 : 1) * (BattleValuation.Worth(h.Unit, h.Damage) + EnchantHandler.LastingValue(cast.Battle, cast.Side, cast.Known, h.Unit)));

    /// <summary>A drain (ADR-151) gives the own stack its share of the damage: its top creature's wounds, and with <c>drain-revive</c> its dead, for good.</summary>
    private static void Drain(CastContext cast, BattleSpellResolver resolver, BattleUnit unit, int health)
    {
        var effect = cast.Effect;
        if (effect.DrainRevives)
        {
            resolver.Wounds.Revive(unit, cast.Known.Spell.Id, health, lasting: true);
            return;
        }

        resolver.Wounds.HealTop(unit, (int)BattleMagic.DrainHeals(effect, unit, health));
    }
}
