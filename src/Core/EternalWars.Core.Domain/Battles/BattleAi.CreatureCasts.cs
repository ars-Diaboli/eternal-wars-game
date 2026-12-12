using EternalWars.Core.Domain.Battles.Spells;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles;

/// <summary>The battle AI's creature casters (ADR-120, ADR-514, ADR-548): which spell a caster casts, at what, or whether it strikes instead.</summary>
internal static partial class BattleAi
{
    /// <summary>
    /// A creature caster's turn (ADR-120): it casts the aim worth most when that beats its own best blow or shot now; a buff goes on the most
    /// valuable own stack it works on when the caster has nothing to hit this turn. A heal (a buff that gives health back, Regrowth) is weighed
    /// like a damage spell instead (ADR-548): the hit points it gives back (<see cref="HealWorth"/>) against the caster's own blow or shot, and
    /// with nothing to hit it is worth at least what any buff is. A caster of several spells weighs each and casts the one whose best aim is
    /// worth most (the first by id on a tie, ADR-514).
    /// </summary>
    private static bool TryCreatureCast(Turn turn)
    {
        var (battle, engine, unit) = (turn.Battle, turn.Engine, turn.Unit);
        var spells = BattleMagic.CreatureSpells(battle, unit);
        if (spells.Count == 0)
        {
            return false;
        }

        var power = BattleMagic.CreatureSpellPower(unit);
        var own = OwnBest(battle, unit, turn.Enemies);
        (long Value, int? Target, CellPosition? Cell, string? Spell) chosen = (0, null, null, null);
        foreach (var known in spells)
        {
            if (known.Effect is not { } effect)
            {
                continue;
            }

            var handler = SpellEffectHandlers.For(effect.Kind);
            var heal = handler.CreatureCastsWhenIdle && IsHeal(effect);
            var whenIdle = handler.CreatureCastsWhenIdle && !heal;
            (long Value, int? Target, CellPosition? Cell, bool Found) best = (0, null, null, false);
            foreach (var (target, cell) in Aims(battle, unit.Side, effect))
            {
                if (BattleMagic.CreatureCastRefusal(battle, unit, target, cell, known.Spell.Id.Value) is not null)
                {
                    continue;
                }

                // A buff other than a heal is cast only when the caster has nothing to hit itself (ADR-120).
                var value = whenIdle && own > 0 ? 0 : Value(new CastContext(battle, unit.Side, known, target, cell, CreaturePower: power));
                if (value > best.Value)
                {
                    best = (value, target, cell, true);
                }
            }

            if (best.Found && (whenIdle || best.Value > own) && (chosen.Spell is null || best.Value > chosen.Value))
            {
                chosen = (best.Value, best.Target, best.Cell, known.Spell.Id.Value);
            }

            long Value(CastContext cast)
            {
                if (!heal)
                {
                    return handler.Value(cast);
                }

                var back = 0L;
                foreach (var stack in cast.Affected())
                {
                    back += HealWorth(battle, unit.Side, known, stack, power);
                }

                return own > 0 ? back : Math.Max(back, handler.Value(cast));
            }
        }

        return chosen.Spell is { } spell && engine.CreatureCast(chosen.Target, chosen.Cell, spell) is null;
    }

    /// <summary>Whether a buff gives health back (Regrowth's regrowth, ADR-548): a creature caster weighs it like a damage spell.</summary>
    internal static bool IsHeal(SpellEffect effect) => effect.Kind == SpellEffectKind.Buff && effect.Modifiers.Regen > 0;

    /// <summary>
    /// What a creature caster's heal is worth on an own stack (ADR-548): the creature value of the hit points it surely gives back, the wound its
    /// top creature carries now up to one round's regrowth (at the caster's power). Later rounds are not counted: they give back only what the
    /// enemy takes off again, and a sim of both ways lost more fights. Nothing for a war machine, an enemy stack or a stack that has the spell
    /// already.
    /// </summary>
    internal static long HealWorth(BattleState battle, BattleSide side, KnownSpell known, BattleUnit unit, int power)
    {
        if (unit.IsMachine || unit.Side != side || unit.Spells.Any(s => s.Spell == known.Spell.Id))
        {
            return 0;
        }

        var regrowth = BattleMagic.Scaled(battle, side, known, known.Effect!.Modifiers.Regen, power);
        return (long)Math.Min(regrowth, unit.Creature.Health - unit.TopHealth) * unit.Creature.FightValue / unit.Creature.Health;
    }

    /// <summary>The unit's own best shot or blow this turn, as the value of the hit points it would take off; 0 when it cannot hit anything.</summary>
    private static long OwnBest(BattleState battle, BattleUnit unit, List<BattleUnit> enemies)
    {
        var canShoot = BattleGrid.CanShootNow(battle, unit);
        var reach = BattleGrid.Reachable(battle, unit);
        long? best = null;
        if (canShoot)
        {
            foreach (var enemy in enemies)
            {
                // The penalty CanShoot worked out is the shot's (RangedPenaltyEighths), so its cover is not traced again.
                if (BattleGrid.CanShoot(battle, unit, enemy, out var penalty))
                {
                    best = Math.Max(best ?? long.MinValue, Score(battle, unit, enemy, isRanged: true, penalty));
                }
            }
        }

        foreach (var enemy in enemies)
        {
            if (BattleGrid.AttackPositions(reach, unit, enemy).Count > 0)
            {
                best = Math.Max(best ?? long.MinValue, Score(battle, unit, enemy, isRanged: false));
            }
        }

        return best ?? 0;
    }
}
