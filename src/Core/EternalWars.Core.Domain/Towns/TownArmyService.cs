using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using static EternalWars.Core.Domain.Commands.CommandGuard;

namespace EternalWars.Core.Domain.Towns;

/// <summary>
/// The commands on a town's armies, on the owner's turn (ADR-046, ADR-457): recruiting into the garrison or the visiting hero, stack upgrades for
/// the price difference, the Undead Transformer, and moving stacks between garrison and visiting hero. Each publishes what it did, then the
/// changed armies.
/// </summary>
internal sealed class TownArmyService(GameState state, IEventPublisher events, EconomyService economy)
{
    internal void Recruit(PlayerId player, MapObjectId townId, Common.CreatureId creature, int count, HeroId? heroId)
    {
        var town = TownService.OwnTown(state, player, townId);
        var (army, hero) = ArmyOf(town, heroId is null ? TownArmy.Garrison : TownArmy.VisitingHero, heroId);
        var line = CheckRecruit(town, creature, count, town.Available, army);

        economy.Spend(player, TownRules.RecruitCost(state, town, state.Creatures.Get(creature), count));
        town.SetAvailable(line.Id, town.AvailableOf(line.Id) - count);
        army.TryAdd(new CreatureStack(creature, count));
        events.Publish(new CreaturesRecruited(town.Id, creature, count, hero?.Id, town.AvailableOf(line.Id)));
        PublishArmy(town, hero);
    }

    /// <summary>
    /// Recruit all (ADR-296): every order as <see cref="Recruit"/> would, checked one after another on copies of the armies and of what waits, then
    /// carried out together and paid in one sum; one refused order refuses them all.
    /// </summary>
    internal void RecruitMany(PlayerId player, MapObjectId townId, IReadOnlyList<RecruitOrder> orders)
    {
        var town = TownService.OwnTown(state, player, townId);
        if (orders.Count == 0)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.recruit.nothing"));
        }

        var garrison = new Army(town.Garrison.Slots);
        Army? heroCopy = null;
        var waiting = new Dictionary<Common.CreatureId, int>(town.Available);
        var cost = ResourceSet.Empty;
        var planned = new List<(RecruitOrder Order, Common.CreatureId Line, Hero? Hero)>();
        foreach (var order in orders)
        {
            var (army, hero) = ArmyOf(town, order.Hero is null ? TownArmy.Garrison : TownArmy.VisitingHero, order.Hero);
            var copy = hero is null ? garrison : heroCopy ??= new Army(army.Slots);
            var line = CheckRecruit(town, order.Creature, order.Count, waiting, copy);
            copy.TryAdd(new CreatureStack(order.Creature, order.Count));
            waiting[line.Id] = waiting.GetValueOrDefault(line.Id) - order.Count;
            cost += TownRules.RecruitCost(state, town, state.Creatures.Get(order.Creature), order.Count);
            planned.Add((order, line.Id, hero));
        }

        economy.Spend(player, cost);
        foreach (var (order, line, hero) in planned)
        {
            town.SetAvailable(line, town.AvailableOf(line) - order.Count);
            (hero?.Army ?? town.Garrison).TryAdd(new CreatureStack(order.Creature, order.Count));
        }

        events.Publish(new CreaturesRecruitedMany(town.Id, orders.ToList()));
        if (planned.Any(p => p.Hero is null))
        {
            PublishArmy(town, null);
        }

        if (planned.Select(p => p.Hero).OfType<Hero>().FirstOrDefault() is { } visitor)
        {
            PublishArmy(town, visitor);
        }
    }

    /// <summary>
    /// The line of a recruit that may go ahead, or a refusal: the town recruits the creature, its dwelling is built (upgraded for an upgraded
    /// creature), at least <paramref name="count"/> of the line wait in <paramref name="waiting"/>, and <paramref name="army"/> has room for it.
    /// </summary>
    private Creatures.CreatureDefinition CheckRecruit(Town town, Common.CreatureId creature, int count, IReadOnlyDictionary<Common.CreatureId, int> waiting, Army army)
    {
        var line = TownRules.LineOf(state, town, creature) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.recruit.not-here",
            ("town", town.Name), ("creature", creature)));
        var upgraded = creature != line.Id;
        if (town.DwellingLevel(line.Id) < (upgraded ? 2 : 1))
        {
            throw new CommandRefusedException(upgraded ? KeyedLine.Of("refusal.recruit.not-upgraded", ("creature", line.Name))
                : KeyedLine.Of("refusal.recruit.no-dwelling", ("town", town.Name), ("creature", line.Name)));
        }

        var left = waiting.GetValueOrDefault(line.Id);
        if (count < 1 || count > left)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.recruit.only-left", ("left", left), ("creature", line.Name)));
        }

        return army.CanAccept(creature) ? line : throw new CommandRefusedException(KeyedLine.Of("refusal.recruit.no-slot"));
    }

    internal void UpgradeStack(PlayerId player, MapObjectId townId, TownArmy which, int slot)
    {
        var town = TownService.OwnTown(state, player, townId);
        var (army, hero) = ArmyOf(town, which, null);
        var stack = (Army.IsValidSlot(slot) ? army[slot] : null) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.slot-empty"));
        Refuse(TownRules.CheckUpgradeLine(state, town, stack.Creature, out var found));
        var line = found!;

        economy.Spend(player, TownRules.UpgradeCost(state, town, line, stack.Count));
        army.Set(slot, new CreatureStack(line.UpgradesTo!.Value, stack.Count));
        events.Publish(new StackUpgraded(town.Id, hero?.Id, slot, line.Id, line.UpgradesTo!.Value, stack.Count));
        PublishArmy(town, hero);
    }

    /// <summary>Upgrade all (ADR-296): the stacks <see cref="TownPlans.Upgrade"/> lists, paid in one sum; refused when it lists none.</summary>
    internal void UpgradeAll(PlayerId player, MapObjectId townId)
    {
        var town = TownService.OwnTown(state, player, townId);
        var plan = TownPlans.Upgrade(state, town);
        if (plan.IsEmpty)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.upgrade.nothing", ("town", town.Name)));
        }

        economy.Spend(player, plan.Cost);
        var hero = TownRules.VisitingHero(state, town);
        foreach (var order in plan.Orders)
        {
            (order.Army == TownArmy.Garrison ? town.Garrison : hero!.Army).Set(order.Slot, new CreatureStack(order.To, order.Count));
        }

        foreach (var order in plan.Orders)
        {
            events.Publish(new StackUpgraded(town.Id, order.Army == TownArmy.Garrison ? null : hero!.Id, order.Slot, order.From, order.To, order.Count));
        }

        if (plan.Orders.Any(o => o.Army == TownArmy.Garrison))
        {
            PublishArmy(town, null);
        }

        if (plan.Orders.Any(o => o.Army == TownArmy.VisitingHero))
        {
            PublishArmy(town, hero);
        }
    }

    /// <summary>
    /// The Undead Transformer (ADR-137) turns the ordered stacks into undead, all or none. Each army is worked out on a copy: every ordered stack
    /// is taken out first, then each result, in the orders' order, joins a stack of the same creature already there (the first one), else takes
    /// its transformed stack's slot; so no result joins a stack another order still has to transform, and the order of the orders loses nothing.
    /// </summary>
    internal void Transform(PlayerId player, MapObjectId townId, IReadOnlyList<TransformOrder> orders)
    {
        var town = TownService.OwnTown(state, player, townId);
        Refuse(UndeadTransformer.CheckTown(town));
        if (orders.Count == 0 || orders.DistinctBy(o => (o.Army, o.Slot)).Count() != orders.Count)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.transform.once"));
        }

        var planned = orders.Select(order =>
        {
            var (army, hero) = ArmyOf(town, order.Army, null);
            var stack = (Army.IsValidSlot(order.Slot) ? army[order.Slot] : null) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.slot-empty"));
            var (transform, refusal) = UndeadTransformer.Of(state, town, stack.Creature, stack.Count, order.Line);
            Refuse(refusal);
            return (Army: army, Hero: hero, order.Slot, Transform: transform!);
        }).ToList();

        foreach (var ofArmy in planned.GroupBy(p => p.Army))
        {
            var result = new Army(ofArmy.Key.Slots);
            foreach (var order in ofArmy)
            {
                result.Set(order.Slot, null);
            }

            foreach (var (_, _, slot, transform) in ofArmy)
            {
                var same = result.Stacks.FirstOrDefault(s => s.Stack.Creature == transform.To);
                var into = same.Stack is null ? slot : same.Slot;
                result.Set(into, new CreatureStack(transform.To, transform.Result + (same.Stack?.Count ?? 0)));
            }

            for (var slot = 0; slot < Army.SlotCount; slot++)
            {
                ofArmy.Key.Set(slot, result[slot]);
            }
        }

        foreach (var (_, hero, slot, transform) in planned)
        {
            events.Publish(new CreaturesTransformed(town.Id, hero?.Id, slot, transform.From, transform.Count, transform.To, transform.Result));
        }

        foreach (var hero in planned.Select(p => p.Hero).Distinct())
        {
            PublishArmy(town, hero);
        }
    }

    internal void MoveStack(PlayerId player, MapObjectId townId, TownArmy from, int fromSlot, TownArmy to, int toSlot, int? count)
    {
        var town = TownService.OwnTown(state, player, townId, exchangeAllowed: true);
        var (source, sourceHero) = ArmyOf(town, from, null);
        var (target, targetHero) = ArmyOf(town, to, null);
        ArmyService.Transfer(source, fromSlot, target, toSlot, count, keepOneStack: from == TownArmy.VisitingHero && to != from);

        PublishArmy(town, sourceHero);
        if (to != from)
        {
            PublishArmy(town, targetHero);
        }
    }

    private (Army Army, Hero? Hero) ArmyOf(Town town, TownArmy which, HeroId? expected)
    {
        if (which == TownArmy.Garrison)
        {
            return (town.Garrison, null);
        }

        var hero = TownRules.VisitingHero(state, town);
        if (hero is null || (expected is { } id && hero.Id != id))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.town.no-visitor", ("town", town.Name)));
        }

        return (hero.Army, hero);
    }

    private void PublishArmy(Town town, Hero? hero)
    {
        if (hero is null)
        {
            events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
        }
        else
        {
            events.Publish(ArmyChanged.Of(hero));
        }
    }
}
