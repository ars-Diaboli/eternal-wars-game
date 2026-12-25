using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using static EternalWars.Core.Domain.Commands.CommandGuard;

namespace EternalWars.Core.Domain.Armies;

/// <summary>
/// Rearranging armies: within one hero at any time on the owner's turn, between two heroes while their
/// exchange is open. A hero always keeps at least one stack.
/// </summary>
public sealed class ArmyService(GameState state, IEventPublisher events)
{
    /// <summary>Sets how the hero's army stands when a battle starts (ADR-462); the session has checked that the hero is the player's.</summary>
    internal void SetFormation(HeroId heroId, ArmyFormation formation)
    {
        var hero = state.GetHero(heroId);
        if (!Enum.IsDefined(formation))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.unknown-formation", ("formation", formation)));
        }

        if (hero.Formation == formation)
        {
            throw new CommandRefusedException(KeyedLine.Of(formation == ArmyFormation.Tight ? Texts.Key("refusal.army.stands-tight")
                : Texts.Key("refusal.army.stands-loose"), ("hero", hero.Name)));
        }

        hero.Formation = formation;
        events.Publish(new HeroFormationChanged(hero.Id, hero.Owner, formation));
    }

    /// <summary>
    /// Moves <paramref name="count"/> creatures (null = the whole stack) from one slot to another. Into an empty
    /// slot or onto the same creature the stacks merge; a whole stack onto a different creature swaps them.
    /// Throws <see cref="InvalidOperationException"/> when the move is not allowed.
    /// </summary>
    internal void MoveStack(PlayerId player, HeroId fromHeroId, int fromSlot, HeroId toHeroId, int toSlot, int? count)
    {
        var from = state.GetHero(fromHeroId);
        var to = state.GetHero(toHeroId);
        if (from.Owner != player || to.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.heroes-not-own"));
        }

        // A garrison hero's own army stays empty: its troops are the town's garrison, moved as the town's (ADR-112, HXS-6).
        if (!state.Heroes.Contains(from) || !state.Heroes.Contains(to))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.garrison-hero"));
        }

        if (from != to && !(state.PendingDecision is HeroExchangeDecision exchange && IsBetween(exchange, from.Id, to.Id)))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.exchange-closed"));
        }

        if (from == to)
        {
            // A hero outside the open exchange waits like the rest of the map.
            NothingPending(state, pending => pending is HeroExchangeDecision open && (open.Hero == from.Id || open.Other == from.Id));
        }

        Transfer(from.Army, fromSlot, to.Army, toSlot, count, keepOneStack: from != to);

        events.Publish(ArmyChanged.Of(from));
        if (to != from)
        {
            events.Publish(ArmyChanged.Of(to));
        }
    }

    /// <summary>
    /// Hands a war machine to the other hero of an open exchange (ADR-070, CMB-3) when the receiver has none in that slot. Machines are slots, so an
    /// offensive machine becomes the receiver's town's kind (<see cref="Battles.WarMachines.OffensiveByTown"/>).
    /// </summary>
    internal void GiveWarMachine(PlayerId player, HeroId fromHeroId, Battles.WarMachineSlot slot, HeroId toHeroId)
    {
        var from = state.GetHero(fromHeroId);
        var to = state.GetHero(toHeroId);
        if (from.Owner != player || to.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.heroes-not-own"));
        }

        if (from == to || state.PendingDecision is not HeroExchangeDecision exchange || !IsBetween(exchange, from.Id, to.Id))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.machine.exchange-closed"));
        }

        if (!from.WarMachines.Contains(slot))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.machine.none", ("hero", from.Name), ("machine", slot)));
        }

        if (to.WarMachines.Contains(slot))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.machine.has-already", ("hero", to.Name), ("machine", slot)));
        }

        from.RemoveWarMachine(slot);
        to.AddWarMachine(slot);
        events.Publish(new WarMachineGiven(from.Id, to.Id, slot));
    }

    /// <summary>
    /// One of the army row's quick arrangements (ADR-407, <see cref="ArmyArrangements"/>): planned whole, checked (the same creatures in all, a hero
    /// keeping a stack), then applied at once; a refusal changes nothing. Returns the stacks that stayed for want of room in the other army.
    /// </summary>
    internal IReadOnlyList<CreatureStack> Arrange(PlayerId player, ArmyRef armyRef, int slot, ArmyArrangement arrangement, ArmyRef? otherRef, int? count)
    {
        var (plan, army, other) = ArmyArrangementPreview.Plan(state, player, armyRef, slot, arrangement, otherRef, count);
        Refuse(plan.Refusal);
        if (!SameCreatures(army!.Army, other?.Army, plan))
        {
            throw new InvalidOperationException($"{arrangement} would change the creatures in the armies.");
        }

        // Both armies are written before either is announced, so a listener never sees the creatures in neither army.
        var changed = Write(army, plan.Army);
        var otherChanged = other is not null && Write(other, plan.Other!);
        if (changed)
        {
            Announce(army);
        }

        if (otherChanged)
        {
            Announce(other!);
        }

        return plan.Stayed;
    }

    /// <summary>Hands every war machine the receiver lacks to the other hero of an open exchange (ADR-407), one <see cref="WarMachineGiven"/> each.</summary>
    internal void GiveWarMachines(PlayerId player, HeroId fromHeroId, HeroId toHeroId)
    {
        var (from, to) = ExchangePair(player, fromHeroId, toHeroId);
        Refuse(ExchangeTransferPreview.MachinesRefusal(from, to));
        var machines = from.WarMachines.Where(m => !to.WarMachines.Contains(m)).Order().ToList();

        foreach (var machine in machines)
        {
            from.RemoveWarMachine(machine);
            to.AddWarMachine(machine);
        }

        foreach (var machine in machines)
        {
            events.Publish(new WarMachineGiven(from.Id, to.Id, machine));
        }
    }

    /// <summary>Whether the plan keeps every creature: seven slots an army, and the same count of each kind over the armies before and after.</summary>
    private static bool SameCreatures(Army army, Army? other, ArrangedArmies plan)
    {
        static Dictionary<CreatureId, int> Count(IEnumerable<CreatureStack?> stacks) =>
            stacks.OfType<CreatureStack>().GroupBy(s => s.Creature).ToDictionary(g => g.Key, g => g.Sum(s => s.Count));

        if (plan.Army.Count != Army.SlotCount || (other is not null && plan.Other?.Count != Army.SlotCount))
        {
            return false;
        }

        var before = Count(army.Slots.Concat(other?.Slots ?? []));
        var after = Count(plan.Army.Concat(plan.Other ?? []));
        return before.Count == after.Count && before.All(b => after.GetValueOrDefault(b.Key) == b.Value);
    }

    /// <summary>Sets the army's slots to the plan's; false when they were so already.</summary>
    private static bool Write(ArrangedArmy army, IReadOnlyList<CreatureStack?> slots)
    {
        if (army.Army.Slots.SequenceEqual(slots))
        {
            return false;
        }

        for (var s = 0; s < Army.SlotCount; s++)
        {
            army.Army.Set(s, slots[s]);
        }

        return true;
    }

    private void Announce(ArrangedArmy army)
    {
        if (army.Hero is { } hero)
        {
            Publish(hero);
        }
        else
        {
            events.Publish(new GarrisonChanged(army.Town!.Id, army.Army.Slots.ToList()));
        }
    }

    private (Hero From, Hero To) ExchangePair(PlayerId player, HeroId fromHeroId, HeroId toHeroId)
    {
        // A garrison hero trades its machines in its town's exchange (HXS-6).
        Refuse(ExchangeTransferPreview.MachinePair(state, player, fromHeroId, toHeroId));
        return (state.GetHero(fromHeroId), state.GetHero(toHeroId));
    }

    /// <summary>Dismisses a stack of an own hero or an own town's garrison for good (ADR-296, <see cref="StackDismissal"/>).</summary>
    internal void Dismiss(PlayerId player, int slot, HeroId? heroId, MapObjectId? townId)
    {
        if ((heroId is null) == (townId is null))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.hero-or-town"));
        }

        if (heroId is { } id)
        {
            var hero = state.MapHero(id) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-on-map", ("hero", id)));
            Refuse(StackDismissal.Check(state, player, hero, slot));
            var stack = hero.Army[slot]!;
            hero.Army.Set(slot, null);
            events.Publish(new StackDismissed(hero.Id, null, slot, stack));
            Publish(hero);
            return;
        }

        var town = state.FindObject(townId!.Value) as Towns.Town ?? throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-town", ("town", townId)));
        Refuse(StackDismissal.Check(state, player, town, slot));
        var dismissed = town.Garrison[slot]!;
        town.Garrison.Set(slot, null);
        events.Publish(new StackDismissed(null, town.Id, slot, dismissed));
        events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
    }

    private static bool IsBetween(HeroExchangeDecision decision, HeroId a, HeroId b) =>
        (decision.Hero == a && decision.Other == b) || (decision.Hero == b && decision.Other == a);

    internal void Publish(Hero hero) => events.Publish(ArmyChanged.Of(hero));

    /// <summary>
    /// The stack move of <see cref="MoveStack"/> between any two armies (heroes, town garrisons); validates before it
    /// mutates. <paramref name="keepOneStack"/>: the source is a hero's army leaving for another army.
    /// </summary>
    internal static void Transfer(Army from, int fromSlot, Army to, int toSlot, int? count, bool keepOneStack)
    {
        if (!Army.IsValidSlot(fromSlot) || !Army.IsValidSlot(toSlot) || (from == to && fromSlot == toSlot))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.invalid-slot"));
        }

        var source = from[fromSlot] ?? throw new CommandRefusedException(KeyedLine.Of("refusal.army.source-empty"));
        var moving = count ?? source.Count;
        if (moving < 1 || moving > source.Count)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.cannot-move", ("asked", moving), ("held", source.Count)));
        }

        var target = to[toSlot];
        var whole = moving == source.Count;
        if (target is not null && target.Creature != source.Creature && !whole)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.army.split-target"));
        }

        var swap = target is not null && target.Creature != source.Creature;
        if (whole && !swap && keepOneStack && from.StackCount == 1)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.hero-last-stack"));
        }

        if (swap)
        {
            from.Set(fromSlot, target);
            to.Set(toSlot, source);
        }
        else
        {
            from.Set(fromSlot, whole ? null : new CreatureStack(source.Creature, source.Count - moving));
            to.Set(toSlot, new CreatureStack(source.Creature, (target?.Count ?? 0) + moving));
        }
    }
}
