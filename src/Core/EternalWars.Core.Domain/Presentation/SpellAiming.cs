using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Target selection shared by battlefield controls. Only the caller submits commands.</summary>
public sealed class SpellAiming
{
    public bool CreatureArmed { get; private set; }

    public void Arm(KnownSpell known, bool creature, int? actor) =>
        (ArmedSpell, CreatureArmed, _firstAim, _armedArea, ArmedFor) = (known.Spell.Id.Value, creature, null, HitsArea(known), actor);

    public void Disarm() => (ArmedSpell, CreatureArmed, _firstAim, ArmedFor) = (null, false, null, null);

    public string? ArmedSpell { get; private set; }

    /// <summary>Whether the armed spell hits an area (an area or a line, for the cursor, ADR-204); null when none is armed.</summary>
    public bool? ArmedSpellIsArea => ArmedSpell is null ? null : _armedArea;

    private bool _armedArea;

    private static bool HitsArea(KnownSpell known) => known.Effect is { } effect && (effect.Reach == Magic.SpellReach.Area || effect.Zone is not null);

    /// <summary>A two-click spell's first aim (ADR-151): the stack a move takes or a drain hits, once clicked; null before.</summary>
    private int? _firstAim;

    /// <summary>The stack whose turn the spell was armed in: the spell is dropped when another acts, a battle opens or the turn leaves this computer.</summary>
    public int? ArmedFor { get; private set; }

    /// <summary>The next click is a two-click spell's second aim: its first-aimed stack still stands (else <see cref="AimTwice"/> aims afresh).</summary>
    public bool SecondAim(BattleState battle) => _firstAim is { } first && battle.FindUnit(first) is { IsAlive: true };

    /// <summary>
    /// A click on the battlefield while a spell is armed: casts it at the stack on the cell (or at the cell, for an area) and returns true; false
    /// when no spell is armed, so the click is an ordinary action. A two-click spell (ADR-151) takes its stack first, then the cell a move goes
    /// to, the own stack a drain heals or the martyr that takes the blows (ADR-152).
    /// </summary>
    public bool TryCastAt(BattleState? battle, CellPosition cell, Action<Func<PlayerId, GameCommand>> act, Action<string> prompt)
    {
        if (ArmedSpell is not { } spell || battle is null)
        {
            return false;
        }

        if (!CreatureArmed && battle.ActiveUnit is { } active && battle.Participant(active.Side).Caster?.Find(spell) is { Effect.TwoClicks: true } known)
        {
            return AimTwice(battle, known, cell, act, prompt);
        }

        var creature = CreatureArmed;
        Disarm();
        if (creature)
        {
            var own = battle.ActiveUnit is { } caster ? BattleMagic.CreatureSpell(battle, caster, spell) : null;
            act(player => new BattleCreatureCastCommand(player, TargetAt(battle, own, cell), cell, spell));
            return true;
        }

        var hero = battle.ActiveUnit is { } acting ? battle.Participant(acting.Side).Caster?.Find(spell) : null;
        act(player => new BattleCastCommand(player, spell, TargetAt(battle, hero, cell), cell));
        return true;
    }

    private bool AimTwice(BattleState battle, KnownSpell known, CellPosition cell, Action<Func<PlayerId, GameCommand>> act, Action<string> prompt)
    {
        var move = !known.Effect!.SecondIsStack; // a move's second aim is the cell it goes to
        if (_firstAim is not { } first || battle.FindUnit(first) is not { IsAlive: true } aimed)
        {
            if (battle.UnitAt(cell) is not { } unit)
            {
                prompt(Texts.Line("aim.battle.pick-stack", ("spell", known.Spell.Name)));
                return true;
            }

            _firstAim = unit.Id;
            prompt(move
                ? Texts.Line("aim.battle.pick-destination", ("spell", known.Spell.Name), ("creature", unit.Creature.Name))
                : known.Effect.DrainPercent > 0
                    ? Texts.Line("aim.battle.pick-drinker", ("spell", known.Spell.Name))
                    : Texts.Line("aim.battle.pick-martyr", ("spell", known.Spell.Name), ("creature", unit.Creature.Name)));
            return true;
        }

        Disarm();
        act(player => move
            ? new BattleCastCommand(player, known.Spell.Id, first, BattleTargeting.SpellPlacement(battle, aimed, cell))
            : new BattleCastCommand(player, known.Spell.Id, first, Second: battle.UnitAt(cell)?.Id));
        return true;
    }

    /// <summary>The stack the spell aimed at the cell targets, a fallen one for a revive (<see cref="BattleState.SpellTargetAt"/>).</summary>
    private static int? TargetAt(BattleState battle, KnownSpell? spell, CellPosition cell) =>
        battle.ActiveUnit is { } active && spell?.Effect is { } effect ? battle.SpellTargetAt(cell, active.Side, effect)?.Id : battle.UnitAt(cell)?.Id;
}
