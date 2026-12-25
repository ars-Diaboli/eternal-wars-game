using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// What a click on the field would do, for the battle's status bar (ADR-314): the subject (the acting stack, or the armed spell) and the detail,
/// "Attack the Wolves: 38–45 damage, 1–2 die; they strike back". A blow, a shot or a damage spell carries its estimate
/// (<see cref="AttackEstimate"/>); a spell that cannot be cast there says why.
/// </summary>
/// <param name="Subject">The acting stack's name, or the armed spell's.</param>
/// <param name="Detail">What the click does, with its estimate or its refusal.</param>
public sealed record BattleHoverLine(string Subject, string Detail)
{
    /// <summary>
    /// The active stack's <paramref name="action"/> where the pointer is (<see cref="BattleTargeting.ActionAt"/>); null when there is none
    /// or no stack acts.
    /// </summary>
    public static BattleHoverLine? Of(BattleState battle, BattleAction? action)
    {
        if (battle.ActiveUnit is not { } active)
        {
            return null;
        }

        var detail = action switch
        {
            MoveAction => Texts.Line("battle.hover.move"),
            AttackAction attack when battle.FindUnit(attack.Target) is { } target => Texts.Line("battle.hover.attack",
                ("creature", target.Creature.Name), ("estimate", Describe(AttackEstimate.Melee(battle, active, target), target, ranged: false))),
            ShootAction shot when battle.FindUnit(shot.Target) is { } target =>
                AttackEstimate.Shot(battle, active, target) is { } estimate
                    ? Texts.Line("battle.hover.shoot", ("creature", target.Creature.Name), ("estimate", Describe(estimate, target, ranged: true)))
                    : Texts.Line("battle.hover.shoot-plain", ("creature", target.Creature.Name)),
            ShootStructureAction structure when battle.Siege?.Find(structure.Structure) is { } aimed =>
                Texts.Line("battle.hover.fire-at", ("structure", BattleNarrator.StructureName(aimed.Kind))),
            AttackStructureAction structure when battle.Siege?.Find(structure.Structure) is { } hit =>
                Texts.Line("battle.hover.attack-structure", ("structure", BattleNarrator.StructureName(hit.Kind))),
            _ => null,
        };
        return detail is null ? null : new BattleHoverLine(active.Creature.Name, detail);
    }

    /// <summary>
    /// The armed spell <paramref name="spell"/> aimed at <paramref name="cell"/>: the hero's (<paramref name="creature"/> false) or the active
    /// creature caster's own (ADR-120). The detail is the refusal, else "Cast at the Wolves" with a damage spell's estimate, or "Cast here" at an
    /// empty cell. The target is <see cref="BattleState.SpellTargetAt"/>'s, a fallen stack for a revive. A two-click spell (ADR-151) names its aim
    /// without checking it: its second click decides; on that <paramref name="secondAim"/> it names the second stack (a move: the cell), with no estimate. Null
    /// when no stack acts or the spell is not known.
    /// </summary>
    public static BattleHoverLine? OfSpell(BattleState battle, CellPosition cell, string spell, bool creature, bool secondAim = false)
    {
        if (battle.ActiveUnit is not { } active)
        {
            return null;
        }

        var known = creature ? BattleMagic.CreatureSpell(battle, active, spell) : battle.Participant(active.Side).Caster?.Find(new Common.SpellId(spell));
        if (known?.Effect is not { } effect)
        {
            return null;
        }

        var target = battle.SpellTargetAt(cell, active.Side, effect);
        if (secondAim)
        {
            // A move's second aim is the cell it goes to; a drain's or a martyr's, the own stack there.
            return new BattleHoverLine(
                known.Spell.Name, target is null || !effect.SecondIsStack
                    ? Texts.Line("battle.hover.second-cell")
                    : Texts.Line("battle.hover.second-stack", ("creature", target.Creature.Name)));
        }

        var refusal = effect.TwoClicks ? null
            : creature ? BattleMagic.CreatureCastRefusal(battle, active, target?.Id, cell, spell)
            : BattleMagic.CastRefusal(battle, active.Side, known.Spell.Id, target?.Id, cell);
        if (refusal is not null)
        {
            return new BattleHoverLine(known.Spell.Name, refusal.Text);
        }

        if (target is null)
        {
            return new BattleHoverLine(known.Spell.Name, Texts.Line("battle.hover.cast-here"));
        }

        if (!target.IsAlive)
        {
            return new BattleHoverLine(known.Spell.Name, Texts.Line("battle.hover.cast-fallen", ("creature", target.Creature.Name)));
        }

        var power = creature ? BattleMagic.CreatureSpellPower(active) : (int?)null;
        var estimate = AttackEstimate.Spell(battle, active.Side, known, target.Id, cell, target, power);
        return new BattleHoverLine(
            known.Spell.Name,
            estimate is null
                ? Texts.Line("battle.hover.cast", ("creature", target.Creature.Name))
                : Texts.Line("battle.hover.cast-damage",
                    ("creature", target.Creature.Name), ("estimate", Describe(estimate, target, ranged: false, spell: true))));
    }

    /// <summary>
    /// "38–45 damage, 1–2 die; they strike back": the damage range, the kills (<see cref="AttackEstimate.Kills"/>) and, for a blow or a shot,
    /// whether the target answers it.
    /// </summary>
    public static string Describe(AttackEstimate estimate, BattleUnit target, bool ranged, bool spell = false)
    {
        var damage = estimate.MinDamage == estimate.MaxDamage
            ? Texts.Line("battle.hover.damage", ("damage", estimate.MinDamage))
            : Texts.Line("battle.hover.damage-range", ("min", estimate.MinDamage), ("max", estimate.MaxDamage));
        var kills = estimate.MinKills == target.Count ? Texts.Line("battle.hover.all-die", ("count", target.Count))
            : estimate.MaxKills == 0 ? Texts.Line("battle.hover.none-die")
            : estimate.MinKills == estimate.MaxKills ? Texts.Plural("battle.hover.die", estimate.MaxKills)
            : Texts.Line("battle.hover.die-range", ("min", estimate.MinKills), ("max", estimate.MaxKills));
        if (spell)
        {
            return Texts.Line("battle.hover.spell-blow", ("damage", damage), ("kills", kills));
        }

        var answer = Texts.Line(!estimate.StrikesBack ? Texts.Key("battle.hover.no-answer")
            : ranged ? Texts.Key("battle.hover.shoot-back") : Texts.Key("battle.hover.strike-back"));
        return Texts.Line("battle.hover.blow", ("damage", damage), ("kills", kills), ("answer", answer));
    }
}
