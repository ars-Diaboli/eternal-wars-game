using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Armies;

/// <summary>The army row's quick arrangements (ADR-407), each one <see cref="Commands.ArrangeArmyCommand"/>.</summary>
public enum ArmyArrangement
{
    /// <summary>One creature of the stack into the army's first free slot (Ctrl + click).</summary>
    SplitOne,

    /// <summary>The stack shared evenly with every free slot of its army; the stack keeps what does not divide (Alt + click, ADR-294).</summary>
    Spread,

    /// <summary>One creature of the stack into every free slot, as far as the stack goes; the stack keeps the rest (Ctrl + Alt + click).</summary>
    Singles,

    /// <summary>Every other stack of the creature in the army into this one (Shift + Alt + click).</summary>
    Gather,

    /// <summary>The stack (or a count of it) to the other army, onto its stack of the creature or into its first free slot (the hover badge).</summary>
    SendStack,

    /// <summary>Every stack of the creature to the other army, as one stack there (Alt + drag).</summary>
    SendKind,

    /// <summary>Every stack to the other army, as many as fit (the exchange's "give the whole army").</summary>
    GiveAll,

    /// <summary>The two armies trade places, slot for slot.</summary>
    Swap,
}

/// <summary>
/// What an arrangement makes of the two armies: their slots afterwards (<see cref="Other"/> null for an arrangement within one army), and the stacks
/// that stayed behind for want of room in the other army. <see cref="Refusal"/> says why nothing can be done instead.
/// </summary>
public sealed record ArrangedArmies(IReadOnlyList<CreatureStack?> Army, IReadOnlyList<CreatureStack?>? Other, IReadOnlyList<CreatureStack> Stayed, KeyedLine? Refusal = null)
{
    /// <summary>The keys of the numbers from two on, in words; an army has seven slots.</summary>
    private static readonly string[] Numbers =
    [
        Texts.Key("army.stayed.two"), Texts.Key("army.stayed.three"), Texts.Key("army.stayed.four"),
        Texts.Key("army.stayed.five"), Texts.Key("army.stayed.six"), Texts.Key("army.stayed.seven"),
    ];

    public bool IsRefused => Refusal is not null;

    /// <summary>What the status bar says of the stacks that stayed ("Two stacks stayed: no free slot."), or null when none did.</summary>
    public KeyedLine? StayedNote => Stayed.Count switch
    {
        0 => null,
        1 => KeyedLine.Of("army.stayed.one"),
        var n => KeyedLine.Plural("army.stayed.many", n, ("number", n - 2 < Numbers.Length ? KeyedLine.Of(Numbers[n - 2]) : n)),
    };

    internal static ArrangedArmies Refused(KeyedLine refusal) => new([], null, [], refusal);
}

/// <summary>
/// Plans the army row's arrangements (ADR-407) without touching the armies, so the rules check and apply a whole result at once and a refusal changes
/// nothing; the screens grey a button with the same refusal. A hero's army leaving for another army always keeps a stack (ADR-153): sending its last
/// stack leaves one creature of it, and giving the whole army leaves one creature of its weakest stack (the lowest tier, then the fewest; HXS-3).
/// Creatures only move or merge, so every creature is still there afterwards, in one army or the other.
/// </summary>
public static class ArmyArrangements
{
    /// <summary>
    /// The result of <paramref name="arrangement"/> on the stack in <paramref name="slot"/> of <paramref name="army"/> (<see cref="ArmyArrangement.GiveAll"/>
    /// and <see cref="ArmyArrangement.Swap"/> ignore the slot). <paramref name="other"/> is the receiving army of the arrangements between two armies;
    /// <paramref name="armyIsHero"/> and <paramref name="otherIsHero"/> say which army must keep a stack. <paramref name="count"/> is how many
    /// <see cref="ArmyArrangement.SendStack"/> sends (null: the whole stack); <paramref name="tier"/> ranks stacks for what
    /// <see cref="ArmyArrangement.GiveAll"/> leaves behind.
    /// </summary>
    public static ArrangedArmies Plan(
        Army army, int slot, ArmyArrangement arrangement, Army? other = null, bool armyIsHero = false, bool otherIsHero = false, int? count = null,
        Func<CreatureId, int>? tier = null)
    {
        ArgumentNullException.ThrowIfNull(army);
        var own = army.Slots.ToArray();
        var between = arrangement is ArmyArrangement.SendStack or ArmyArrangement.SendKind or ArmyArrangement.GiveAll or ArmyArrangement.Swap;
        if (between && (other is null || other == army))
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.no-other"));
        }

        if (count is not null && arrangement != ArmyArrangement.SendStack)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.only-sending-counts"));
        }

        var needsStack = arrangement is not (ArmyArrangement.GiveAll or ArmyArrangement.Swap);
        if (needsStack && (!Army.IsValidSlot(slot) || own[slot] is null))
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.slot-empty"));
        }

        var theirs = other?.Slots.ToArray();
        return arrangement switch
        {
            ArmyArrangement.SplitOne => SplitOne(own, slot),
            ArmyArrangement.Spread => Spread(own, slot),
            ArmyArrangement.Singles => Singles(own, slot),
            ArmyArrangement.Gather => Gather(own, slot),
            ArmyArrangement.SendStack => SendStack(own, theirs!, slot, armyIsHero, count),
            ArmyArrangement.SendKind => SendKind(own, theirs!, slot, armyIsHero),
            ArmyArrangement.GiveAll => GiveAll(own, theirs!, armyIsHero, tier ?? (_ => 0)),
            ArmyArrangement.Swap => Swap(own, theirs!, armyIsHero, otherIsHero),
            _ => throw new ArgumentOutOfRangeException(nameof(arrangement), arrangement, null),
        };
    }

    private static ArrangedArmies SplitOne(CreatureStack?[] own, int slot)
    {
        var stack = own[slot]!;
        if (stack.Count < 2)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.no-split"));
        }

        var free = Array.IndexOf(own, null);
        if (free < 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.full"));
        }

        own[slot] = new CreatureStack(stack.Creature, stack.Count - 1);
        own[free] = new CreatureStack(stack.Creature, 1);
        return Within(own);
    }

    /// <summary>As even as whole creatures allow: the stack and each free slot get the same share, the stack also what does not divide.</summary>
    private static ArrangedArmies Spread(CreatureStack?[] own, int slot)
    {
        var stack = own[slot]!;
        var empty = FreeSlots(own);
        var parts = Math.Min(empty.Count + 1, stack.Count);
        if (parts < 2)
        {
            return ArrangedArmies.Refused(stack.Count < 2 ? KeyedLine.Of("refusal.army.no-spread") : KeyedLine.Of("refusal.army.full"));
        }

        var share = stack.Count / parts;
        foreach (var free in empty.Take(parts - 1))
        {
            own[free] = new CreatureStack(stack.Creature, share);
        }

        own[slot] = new CreatureStack(stack.Creature, stack.Count - (share * (parts - 1)));
        return Within(own);
    }

    private static ArrangedArmies Singles(CreatureStack?[] own, int slot)
    {
        var stack = own[slot]!;
        var empty = FreeSlots(own);
        var singles = Math.Min(empty.Count, stack.Count - 1);
        if (singles < 1)
        {
            return ArrangedArmies.Refused(stack.Count < 2 ? KeyedLine.Of("refusal.army.no-split") : KeyedLine.Of("refusal.army.full"));
        }

        foreach (var free in empty.Take(singles))
        {
            own[free] = new CreatureStack(stack.Creature, 1);
        }

        own[slot] = new CreatureStack(stack.Creature, stack.Count - singles);
        return Within(own);
    }

    private static ArrangedArmies Gather(CreatureStack?[] own, int slot)
    {
        var creature = own[slot]!.Creature;
        var others = Enumerable.Range(0, Army.SlotCount).Where(s => s != slot && own[s]?.Creature == creature).ToList();
        if (others.Count == 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.nothing-to-gather"));
        }

        var total = own[slot]!.Count + others.Sum(s => own[s]!.Count);
        foreach (var s in others)
        {
            own[s] = null;
        }

        own[slot] = new CreatureStack(creature, total);
        return Within(own);
    }

    private static ArrangedArmies SendStack(CreatureStack?[] own, CreatureStack?[] theirs, int slot, bool armyIsHero, int? count)
    {
        var stack = own[slot]!;
        if (count is { } asked && (asked < 1 || asked > stack.Count))
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.cannot-send", ("asked", asked), ("held", stack.Count)));
        }

        var moving = count ?? stack.Count;
        if (armyIsHero && moving == stack.Count && Stacks(own) == 1)
        {
            if (count is not null || stack.Count < 2)
            {
                return ArrangedArmies.Refused(KeyedLine.Of("refusal.hero-last-stack"));
            }

            moving = stack.Count - 1; // the last stack leaves one creature behind
        }

        var into = Receiver(theirs, stack.Creature);
        if (into < 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.other-full"));
        }

        own[slot] = moving == stack.Count ? null : new CreatureStack(stack.Creature, stack.Count - moving);
        theirs[into] = new CreatureStack(stack.Creature, (theirs[into]?.Count ?? 0) + moving);
        return new ArrangedArmies(own, theirs, []);
    }

    private static ArrangedArmies SendKind(CreatureStack?[] own, CreatureStack?[] theirs, int slot, bool armyIsHero)
    {
        var creature = own[slot]!.Creature;
        var kind = Enumerable.Range(0, Army.SlotCount).Where(s => own[s]?.Creature == creature).ToList();
        var total = kind.Sum(s => own[s]!.Count);
        var keepOne = armyIsHero && kind.Count == Stacks(own);
        if (keepOne && total < 2)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.hero-last-stack"));
        }

        var into = Receiver(theirs, creature);
        if (into < 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.other-full"));
        }

        foreach (var s in kind)
        {
            own[s] = null;
        }

        if (keepOne)
        {
            own[slot] = new CreatureStack(creature, 1);
        }

        var moving = keepOne ? total - 1 : total;
        theirs[into] = new CreatureStack(creature, (theirs[into]?.Count ?? 0) + moving);
        return new ArrangedArmies(own, theirs, []);
    }

    /// <summary>
    /// Every stack in slot order onto the other army's stack of its creature, else into its first free slot; the stacks that find neither stay. A hero
    /// that would give everything keeps one creature of its weakest stack.
    /// </summary>
    private static ArrangedArmies GiveAll(CreatureStack?[] own, CreatureStack?[] theirs, bool armyIsHero, Func<CreatureId, int> tier)
    {
        if (Stacks(own) == 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.nothing-to-give"));
        }

        var (army, other, stayed) = Give(own, theirs, keep: null);
        if (armyIsHero && stayed.Count == 0)
        {
            var weakest = Enumerable.Range(0, Army.SlotCount).Where(s => own[s] is not null)
                .OrderBy(s => tier(own[s]!.Creature)).ThenBy(s => own[s]!.Count).ThenByDescending(s => s).First();
            (army, other, stayed) = Give(own, theirs, keep: weakest);
        }

        if (other.SequenceEqual(theirs))
        {
            return ArrangedArmies.Refused(armyIsHero && stayed.Count == 0 ? KeyedLine.Of("refusal.hero-last-stack") : KeyedLine.Of("refusal.army.other-full"));
        }

        return new ArrangedArmies(army, other, stayed);
    }

    /// <summary>One pass of <see cref="GiveAll"/>: the stack in <paramref name="keep"/> leaves one creature behind.</summary>
    private static (CreatureStack?[] Army, CreatureStack?[] Other, List<CreatureStack> Stayed) Give(CreatureStack?[] source, CreatureStack?[] target, int? keep)
    {
        var own = (CreatureStack?[])source.Clone();
        var theirs = (CreatureStack?[])target.Clone();
        var stayed = new List<CreatureStack>();
        for (var s = 0; s < Army.SlotCount; s++)
        {
            if (own[s] is not { } stack)
            {
                continue;
            }

            var moving = s == keep ? stack.Count - 1 : stack.Count;
            if (moving == 0)
            {
                continue;
            }

            var into = Receiver(theirs, stack.Creature);
            if (into < 0)
            {
                stayed.Add(stack);
                continue;
            }

            own[s] = moving == stack.Count ? null : new CreatureStack(stack.Creature, stack.Count - moving);
            theirs[into] = new CreatureStack(stack.Creature, (theirs[into]?.Count ?? 0) + moving);
        }

        return (own, theirs, stayed);
    }

    private static ArrangedArmies Swap(CreatureStack?[] own, CreatureStack?[] theirs, bool armyIsHero, bool otherIsHero)
    {
        if (Stacks(own) == 0 && Stacks(theirs) == 0)
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.army.both-empty"));
        }

        if ((armyIsHero && Stacks(theirs) == 0) || (otherIsHero && Stacks(own) == 0))
        {
            return ArrangedArmies.Refused(KeyedLine.Of("refusal.hero-last-stack"));
        }

        // A swap that changes nothing is refused, so it is not logged (ADR-525).
        return own.SequenceEqual(theirs) ? ArrangedArmies.Refused(KeyedLine.Of("refusal.army.same")) : new ArrangedArmies(theirs, own, []);
    }

    private static ArrangedArmies Within(CreatureStack?[] own) => new(own, null, []);

    /// <summary>The army's stack of the creature, else its first free slot; -1 for neither.</summary>
    private static int Receiver(CreatureStack?[] army, CreatureId creature)
    {
        var same = Array.FindIndex(army, s => s?.Creature == creature);
        return same >= 0 ? same : Array.IndexOf(army, null);
    }

    private static List<int> FreeSlots(CreatureStack?[] army) => [.. Enumerable.Range(0, Army.SlotCount).Where(s => army[s] is null)];

    private static int Stacks(CreatureStack?[] army) => army.Count(s => s is not null);
}
