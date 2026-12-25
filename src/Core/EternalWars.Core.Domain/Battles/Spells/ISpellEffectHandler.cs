using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>
/// What one <see cref="SpellEffectKind"/> does in battle, side by side with what the AI thinks it is worth: its own checks on the aim, how a cast
/// works, and its value. The aim checks every kind shares (reach, sides, immunities, Martyrdom, drains) are <see cref="BattleMagic"/>'s; the
/// handler for a kind is <see cref="SpellEffectHandlers.For"/>.
/// </summary>
internal interface ISpellEffectHandler
{
    /// <summary>The kind this handler works.</summary>
    SpellEffectKind Kind { get; }

    /// <summary>
    /// Whether a war machine takes the spell with no filter or the ground filter (the <c>machine</c> filter aims at machines whatever the kind).
    /// </summary>
    bool HitsMachines { get; }

    /// <summary>Whether the spell works on a stack in Stasis (ADR-123).</summary>
    bool PassesStasis { get; }

    /// <summary>A creature caster casts it only when it has nothing to hit itself this turn, and then whatever its worth (ADR-120).</summary>
    bool CreatureCastsWhenIdle { get; }

    /// <summary>
    /// Whether the effect works on the enemy (damage, curses, kills, field zones, the enemy's dispel) rather than on own stacks (healing, revives,
    /// buffs, the own dispel); a field or area spell may still hit own stacks. Creature spell resistance and the army's immunities count against a
    /// hostile spell (<see cref="SpellEffect.IsHostile"/>).
    /// </summary>
    bool IsHostile(SpellEffect effect);

    /// <summary>Whether the effect is aimed at a stack of either side (a dispel of any spell; <see cref="SpellEffect.EitherSide"/>).</summary>
    bool EitherSide(SpellEffect effect);

    /// <summary>
    /// What the effect is aimed at with a second click after its stack (<see cref="SpellEffect.SecondAim"/>): the cell a move goes to (ADR-151),
    /// the own stack a drain heals (ADR-151) or the own stack that takes the blows (Martyrdom, ADR-152); none for the rest.
    /// </summary>
    SpellSecondAim SecondAim(SpellEffect effect);

    /// <summary>Why the kind cannot be cast now whatever its aim (no room to summon, Raise Dead already working), or null.</summary>
    KeyedLine? CastRefusal(CastContext cast);

    /// <summary>
    /// Why the kind cannot be aimed at the stack, checked before whether the spell works on it (nothing to revive or dispel, a stack too strong to
    /// take), or null.
    /// </summary>
    KeyedLine? AimRefusal(CastContext cast, BattleUnit unit);

    /// <summary>Why the kind cannot be aimed at a stack it works on (the move's cell, copies, a copy's room), or null.</summary>
    KeyedLine? AffectedRefusal(CastContext cast, BattleUnit unit);

    /// <summary>Why the cast's second stack (<see cref="CastContext.Second"/>: a drain's drinker, a martyr) cannot be taken, checked last, or null.</summary>
    KeyedLine? SecondRefusal(CastContext cast, BattleUnit unit);

    /// <summary>
    /// The own stack the AI picks as the second aim of a cast at <paramref name="target"/> (a drain's drinker, a martyr), with what it adds to the
    /// cast's worth; null when the kind has no second stack or no stack would gain.
    /// </summary>
    (int Id, long Worth)? ChooseSecond(BattleState battle, BattleSide side, KnownSpell known, int? target);

    /// <summary>Whether a <c>targets N</c> spell also takes this other stack of the aimed side it works on.</summary>
    bool SpreadsTo(BattleUnit unit);

    /// <summary>Works a cast that passed every check, publishing what happens, in order.</summary>
    void Apply(CastContext cast, BattleSpellResolver resolver);

    /// <summary>What the cast is worth to the AI, in creature value (ADR-120, ADR-123); 0 or less is not cast.</summary>
    long Value(CastContext cast);

    /// <summary>Where the AI tries a hero's spell of this kind (each is then checked and valued).</summary>
    IEnumerable<(int? Target, CellPosition? Cell)> Aims(BattleState battle, BattleSide side, SpellEffect effect);
}
