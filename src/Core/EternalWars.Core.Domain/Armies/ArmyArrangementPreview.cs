using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Armies;

/// <summary>
/// What an <see cref="Commands.ArrangeArmyCommand"/> would do now (ADR-407), by the checks <see cref="ArmyService"/> applies: the armies it names
/// resolved, the pair allowed, then <see cref="ArmyArrangements.Plan"/>. The screens grey a button with its refusal and read the stacks that would
/// stay from it before they send the command, since a LAN client gets no outcome back.
/// </summary>
public static class ArmyArrangementPreview
{
    /// <summary>The plan of the arrangement, or why <paramref name="player"/> cannot make it now.</summary>
    public static ArrangedArmies Of(
        GameState state, PlayerId player, ArmyRef army, int slot, ArmyArrangement arrangement, ArmyRef? other = null, int? count = null) =>
        Plan(state, player, army, slot, arrangement, other, count).Plan;

    /// <summary>The plan with the armies it was made on (null when refused before planning).</summary>
    internal static PlannedArrangement Plan(
        GameState state, PlayerId player, ArmyRef armyRef, int slot, ArmyArrangement arrangement, ArmyRef? otherRef, int? count)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(armyRef);
        var between = arrangement is ArmyArrangement.SendStack or ArmyArrangement.SendKind or ArmyArrangement.GiveAll or ArmyArrangement.Swap;
        if (Resolve(state, player, armyRef, out var army) is { } refusal)
        {
            return PlannedArrangement.Refused(refusal);
        }

        ArrangedArmy? other = null;
        if (between)
        {
            if (otherRef is null)
            {
                return PlannedArrangement.Refused(KeyedLine.Of("refusal.army.name-receiver"));
            }

            if ((Resolve(state, player, otherRef, out other) ?? CheckBetween(state, army!, other!)) is { } pairRefusal)
            {
                return PlannedArrangement.Refused(pairRefusal);
            }
        }
        else if (army!.Town is null && state.PendingDecision is not null
                 && !(state.PendingDecision is HeroExchangeDecision exchange && army.Hero is { } own && (exchange.Hero == own.Id || exchange.Other == own.Id)))
        {
            // Only the exchange's own two heroes arrange their stacks while it waits; any other hero waits with the rest of the map.
            return PlannedArrangement.Refused(CommandGuard.DecisionPending);
        }

        var plan = ArmyArrangements.Plan(army!.Army, slot, arrangement, other?.Army, army.Hero is not null, other?.Hero is not null, count, Tier);
        return new PlannedArrangement(plan, army, other);

        int Tier(CreatureId creature) => state.Creatures.TryGet(creature, out var definition) ? definition.Tier : 0;
    }

    private static KeyedLine? Resolve(GameState state, PlayerId player, ArmyRef reference, out ArrangedArmy? army)
    {
        army = null;
        if ((reference.Hero is null) == (reference.Town is null))
        {
            return KeyedLine.Of("refusal.army.hero-or-town-army");
        }

        if (reference.Hero is { } heroId)
        {
            if (state.MapHero(heroId) is not { } hero)
            {
                return KeyedLine.Of("refusal.unknown-hero", ("hero", heroId.Value));
            }

            if (hero.Owner != player)
            {
                return KeyedLine.Of("refusal.hero-not-owned", ("hero", hero.Name), ("player", player));
            }

            army = new ArrangedArmy(hero.Army, hero, null, default);
            return null;
        }

        if (state.FindObject(reference.Town!.Value) is not Town town)
        {
            return KeyedLine.Of("refusal.not-a-town", ("town", reference.Town));
        }

        if (town.Owner != player)
        {
            return KeyedLine.Of("refusal.town-not-owned", ("town", town.Name), ("player", player));
        }

        // The town's own exchange (HXS-6) lets its garrison and its visitor trade; any other question waits.
        if (state.PendingDecision is not null && !(state.PendingDecision is HeroExchangeDecision exchange && exchange.Town == town.Id))
        {
            return CommandGuard.DecisionPending;
        }

        if (reference.Which == TownArmy.Garrison)
        {
            army = new ArrangedArmy(town.Garrison, null, town, reference.Which);
            return null;
        }

        if (TownRules.VisitingHero(state, town) is not { } visitor)
        {
            return KeyedLine.Of("refusal.town.no-visitor", ("town", town.Name));
        }

        army = new ArrangedArmy(visitor.Army, visitor, town, reference.Which);
        return null;
    }

    /// <summary>Two heroes whose exchange is open, or the garrison and the visiting hero of one town.</summary>
    private static KeyedLine? CheckBetween(GameState state, ArrangedArmy army, ArrangedArmy other)
    {
        if (army.Town is not null || other.Town is not null)
        {
            return army.Town != other.Town || army.Which == other.Which ? KeyedLine.Of("refusal.army.town-stacks") : null;
        }

        var (a, b) = (army.Hero!.Id, other.Hero!.Id);
        return a == b || state.PendingDecision is not HeroExchangeDecision exchange
                      || !((exchange.Hero == a && exchange.Other == b) || (exchange.Hero == b && exchange.Other == a))
            ? KeyedLine.Of("refusal.army.exchange-closed")
            : null;
    }
}

/// <summary>An army a command names, with the hero or town it belongs to.</summary>
internal sealed record ArrangedArmy(Army Army, Hero? Hero, Town? Town, TownArmy Which);

/// <summary>An arrangement's plan, with the armies it was made on.</summary>
internal sealed record PlannedArrangement(ArrangedArmies Plan, ArrangedArmy? Army, ArrangedArmy? Other)
{
    internal static PlannedArrangement Refused(KeyedLine refusal) => new(ArrangedArmies.Refused(refusal), null, null);
}
