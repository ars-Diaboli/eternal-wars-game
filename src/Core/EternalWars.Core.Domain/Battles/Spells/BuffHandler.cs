using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>
/// A buff on own stacks (<see cref="EnchantHandler"/>); a creature caster casts one only when it has nothing to hit itself (ADR-120). Martyrdom
/// (ADR-152) is aimed a second time, at the own stack that takes the blows.
/// </summary>
internal sealed class BuffHandler : EnchantHandler
{
    public override SpellEffectKind Kind => SpellEffectKind.Buff;

    public override bool CreatureCastsWhenIdle => true;

    public override SpellSecondAim SecondAim(SpellEffect effect) => effect.Modifiers.MartyrPercent > 0 ? SpellSecondAim.Stack : SpellSecondAim.None;

    public override KeyedLine? SecondRefusal(CastContext cast, BattleUnit unit) =>
        cast.Effect.Modifiers.MartyrPercent > 0 ? MartyrRefusal(cast.Battle, cast.Side, cast.Known, unit, cast.Second) : null;

    /// <summary>
    /// The martyr the AI picks (ADR-152, proposal): the other own creature stack with the most health, not a copy and not in Stasis; it adds
    /// nothing to the spell's worth.
    /// </summary>
    public override (int Id, long Worth)? ChooseSecond(BattleState battle, BattleSide side, KnownSpell known, int? target) =>
        known.Effect!.Modifiers.MartyrPercent > 0
            ? battle.LivingArmyOf(side).Where(u => u.Id != target && !u.IsCopy && !u.Has(SpellStatus.Stasis))
                .OrderByDescending(u => u.TotalHealth).ThenBy(u => u.Id)
                .Select(u => ((int Id, long Worth)?)(u.Id, 0L))
                .FirstOrDefault()
            : null;

    /// <summary>
    /// Why the stack cannot take the blows for the aimed one (Martyrdom, ADR-152), or null: it is another living own creature stack, not a copy,
    /// not in Stasis.
    /// </summary>
    private static KeyedLine? MartyrRefusal(BattleState battle, BattleSide side, KnownSpell known, BattleUnit guarded, int? martyr) =>
        martyr is not { } id ? KeyedLine.Of("refusal.cast.needs-martyr", ("spell", known.Spell.Name))
        : battle.FindUnit(id) is { IsAlive: true, IsMachine: false, IsCopy: false } unit && unit != guarded && unit.Side == side && !unit.Has(SpellStatus.Stasis)
            ? null
            : KeyedLine.Of("refusal.cast.wrong-martyr", ("spell", known.Spell.Name));
}
