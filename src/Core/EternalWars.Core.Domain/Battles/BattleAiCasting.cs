using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Battles.Spells;
using EternalWars.Core.Events;
using EternalWars.Core.Domain.Magic;
using static EternalWars.Core.Domain.Battles.BattleAi;
using static EternalWars.Core.Domain.Battles.BattleValuation;

namespace EternalWars.Core.Domain.Battles;

/// <summary>Hero and creature spell selection and short look-ahead.</summary>
internal static class BattleAiCasting
{
    /// <summary>
    /// When the turn lets it, a hero with a spell book casts the spell worth most, once a round (ADR-110, <see cref="Cast"/>); the unit still acts,
    /// unless the spell ended its turn.
    /// </summary>
    internal static bool TryCast(Turn turn)
    {
        if (!turn.MayCast)
        {
            return false;
        }

        Cast(turn.Battle, turn.Engine, turn.Unit, turn.Level, turn.MayLookAhead);
        return turn.Battle.ActiveUnit != turn.Unit;
    }

    /// <summary>
    /// The hero's cast for the turn: the spell and aim worth most (<see cref="CastOptions"/>); nothing is cast when no aim is worth anything. From
    /// <see cref="BattleAiLevel.CastAhead"/> on (ADR-188 e), on its side's first turn of the round, the best aims of the
    /// <see cref="LookAheadSpells"/> best spells and casting nothing are each played out on a copy of the battle (<see cref="Outlook"/>), and
    /// the one that leaves the side best off is chosen (on a tie, the one that looked best); the hero then casts on no other turn of that round.
    /// </summary>
    private static void Cast(BattleState battle, BattleEngine engine, BattleUnit unit, BattleAiLevel level, bool mayLookAhead)
    {
        var side = unit.Side;
        if (battle.Participant(side).Caster is null || battle.HasCastThisRound(side))
        {
            return;
        }

        var lookAhead = level >= BattleAiLevel.CastAhead && mayLookAhead;
        if (lookAhead && !IsFirstTurnOfRound(battle, unit))
        {
            return; // the round's cast was weighed on the side's first turn (asked first: weighing the casts draws nothing and changes nothing)
        }

        var options = CastOptions(battle, side);
        if (options.Count == 0)
        {
            return;
        }

        var pick = options[0];
        if (lookAhead)
        {
            // The best-looking cast wins a tie with the others and with casting nothing: the look-ahead overrules it only when it sees better.
            var best = long.MinValue;
            foreach (var option in options.DistinctBy(o => o.Spell).Take(LookAheadSpells))
            {
                var outlook = Outlook(battle, unit, option, level);
                if (outlook > best)
                {
                    (best, pick) = (outlook, option);
                }
            }

            if (Outlook(battle, unit, null, level) > best)
            {
                return;
            }
        }

        engine.Cast(side, pick.Spell, pick.Target, pick.Cell, pick.Second);
    }

    /// <summary>A hero's cast the AI weighs: the spell, its aim and second aim, and what it is worth by the spell's own measure.</summary>
    internal readonly record struct CastOption(long Value, Common.SpellId Spell, int? Target, CellPosition? Cell, int? Second);

    /// <summary>
    /// Every cast of the hero's spells it has the mana for, with what it is worth (the creature value of the hit points it takes off enemy stacks,
    /// less that of own stacks it hits; a lasting effect's share), best first; only those worth something.
    /// </summary>
    internal static List<CastOption> CastOptions(BattleState battle, BattleSide side)
    {
        var caster = battle.Participant(side).Caster!;
        var options = new List<CastOption>();
        foreach (var known in caster.Spells.Where(s => s.Effect is not null).OrderBy(s => s.Spell.Id))
        {
            if (battle.ManaOf(side) < BattleMagic.Cost(battle, side, known))
            {
                continue;
            }

            var effect = known.Effect!;
            var handler = SpellEffectHandlers.For(effect.Kind);
            foreach (var (target, cell) in handler.Aims(battle, side, effect))
            {
                var second = handler.ChooseSecond(battle, side, known, target);
                if (BattleMagic.CastRefusal(battle, side, known.Spell.Id, target, cell, second?.Id) is not null)
                {
                    continue;
                }

                var value = handler.Value(new CastContext(battle, side, known, target, cell, second?.Id)) + (second?.Worth ?? 0);
                if (value > 0)
                {
                    options.Add(new CastOption(value, known.Spell.Id, target, cell, second?.Id));
                }
            }
        }

        // A stable sort: of aims worth the same, the first found stays first, as the AI has always picked.
        return [.. options.OrderByDescending(o => o.Value)];
    }

    /// <summary>How many of the hero's spells (each at its best aim) the look-ahead plays out, besides casting nothing (ADR-188 e, proposal).</summary>
    public const int LookAheadSpells = 3;

    /// <summary>A bound on the turns one look-ahead plays (a round has at most a few dozen).</summary>
    private const int LookAheadTurns = 200;

    /// <summary>Mixed into the battle's generator state for the look-ahead's own, so that it neither foresees nor draws this battle's rolls.</summary>
    private const ulong LookAheadSeed = 0x5EED_A11E_AD00_0188;

    /// <summary>
    /// Whether this is the side's first turn of the round (ADR-188 e): the unit has not waited, and every other own stack but a war machine is still
    /// to act. The look-ahead is tried then only, so that it costs a few plays a round.
    /// </summary>
    private static bool IsFirstTurnOfRound(BattleState battle, BattleUnit unit) =>
        !battle.WaitedThisRound.Contains(unit.Id)
        && battle.LivingUnitsOf(unit.Side).All(u => u == unit || u.IsMachine || battle.Queue.Contains(u.Id));

    /// <summary>
    /// What the side has at the end of the next round if the hero casts <paramref name="option"/> now, or nothing (null): a copy of the battle with
    /// a generator of its own, the cast made, then every turn played by this AI for both sides (<see cref="TakeTurn"/>, as the game plays a turn,
    /// but nobody retreats), the side's hero casting nothing more (so each option is one cast against none) and the enemy's casting as usual,
    /// without looking ahead; <see cref="Standing"/> of the copy then. The copies share the battle's kept searches (<see cref="BattleGrid.ShareSearches"/>), so the ways the others walked are not searched again.
    /// </summary>
    private static long Outlook(BattleState battle, BattleUnit unit, CastOption? option, BattleAiLevel level)
    {
        var copy = battle.Copy(new GameRandom(battle.Random.State ^ LookAheadSeed));
        BattleGrid.ShareSearches(battle, copy);
        var unheard = new EventBus();
        if (option is { } cast && new BattleEngine(copy, unheard).Cast(unit.Side, cast.Spell, cast.Target, cast.Cell, cast.Second) is not null)
        {
            return long.MinValue;
        }

        var until = battle.Round + 1;
        for (var turn = 0; turn < LookAheadTurns && copy.Phase == BattlePhase.Fighting && copy.Round <= until && copy.ActiveUnit is { } active; turn++)
        {
            TakeTurn(copy, new BattleEngine(copy, unheard), level, mayRetreat: false, mayCast: active.Side != unit.Side, mayLookAhead: false);
        }

        return Standing(copy, unit.Side);
    }

    /// <summary>
    /// Where a spell may be aimed: each enemy stack for a hostile stack spell, each own stack for a friendly one (and each own stack destroyed in the
    /// battle for a revive that brings them back), every stack for one aimed at either side; the centre of each enemy stack for an area; nowhere for
    /// a side or the field.
    /// </summary>
    internal static IEnumerable<(int? Target, CellPosition? Cell)> Aims(BattleState battle, BattleSide side, Magic.SpellEffect effect) => effect.Reach switch
    {
        Magic.SpellReach.Stack when SpellEffectHandlers.For(effect.Kind) is var handler => battle.Units
            .Where(u => handler.EitherSide(effect) || (u.Side != side) == handler.IsHostile(effect))
            .Where(u => u.IsAlive || BattleMagic.IsFallen(battle, side, effect, u))
            .OrderBy(u => u.Id).Select(u => ((int?)u.Id, (CellPosition?)null)),
        Magic.SpellReach.Area => battle.LivingUnitsOf(side.Opponent()).OrderBy(u => u.Id)
            .Select(u => ((int?)null, (CellPosition?)new CellPosition(u.Position.X + (u.Width / 2), u.Position.Y + (u.Height / 2)))),
        _ => [(null, null)],
    };

    /// <summary>
    /// A creature caster's turn (ADR-120): it casts the aim worth most when that beats its own best blow or shot now; a buff goes on the most
    /// valuable own stack it works on when the caster has nothing to hit this turn. A heal (a buff that gives health back, Regrowth) is weighed
    /// like a damage spell instead (ADR-548): the hit points it gives back (<see cref="HealWorth"/>) against the caster's own blow or shot, and
    /// with nothing to hit it is worth at least what any buff is. A caster of several spells weighs each and casts the one whose best aim is
    /// worth most (the first by id on a tie, ADR-514).
    /// </summary>
    internal static bool TryCreatureCast(Turn turn)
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
