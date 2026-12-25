using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Domain.Commands.CommandGuard;

namespace EternalWars.Core.Domain.Towns;

/// <summary>
/// Caravans (ADR-054): hiring creatures from owned map dwellings for a town, and sending troops between own towns. The
/// creatures are taken (and paid for) at once and arrive at the start of the owner's turn after the travel time. Each day
/// the route is checked again: when it is blocked the caravan returns, when the destination changed hands the creatures
/// scatter (user decisions, 2026-10-17).
/// </summary>
public sealed class CaravanService(GameState state, IEventPublisher events, EconomyService economy) : Turns.ITurnPhaseParticipant
{
    void Turns.ITurnPhaseParticipant.PrepareTurn(PlayerId player) => Advance(player);

    /// <summary>Hires creatures from an owned dwelling for the town (its governor's Stewardship discount applies).</summary>
    internal void Order(PlayerId player, MapObjectId townId, MapObjectId dwellingId, int count)
    {
        var town = OwnTown(player, townId);
        var dwelling = state.FindObject(dwellingId) as CreatureDwelling ?? throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-dwelling",
            ("object", dwellingId)));
        Refuse(CaravanRules.CheckOrder(state, town, dwelling, count));

        var creature = state.Creatures.Get(dwelling.Creature);
        var route = CaravanRules.RouteBetween(state, dwelling, town, out _)!;
        var price = TownRules.RecruitCost(state, town, creature, count);
        economy.Spend(player, price);

        dwelling.Available = (dwelling.Available ?? 0) - count;
        Dispatch(new Caravan(state.NextCaravanId(), player, dwelling.Id, town.Id, creature.Id, count, route.Days, price));
        events.Publish(new DwellingRecruited(dwelling.Id, null, creature.Id, count, dwelling.Available.Value));
    }

    /// <summary>Takes a stack (or part of it) out of a garrison and sends it to another own town.</summary>
    internal void Send(PlayerId player, MapObjectId fromId, int slot, MapObjectId toId, int? count)
    {
        var from = OwnTown(player, fromId);
        var to = OwnTown(player, toId);
        Refuse(CaravanRules.CheckSend(state, from, slot, to, count));

        var stack = from.Garrison[slot]!;
        var number = count ?? stack.Count;
        var route = CaravanRules.RouteBetween(state, from, to, out _)!;
        from.Garrison.Set(slot, number == stack.Count ? null : new CreatureStack(stack.Creature, stack.Count - number));
        events.Publish(new GarrisonChanged(from.Id, from.Garrison.Slots.ToList()));
        Dispatch(new Caravan(state.NextCaravanId(), player, from.Id, to.Id, stack.Creature, number, route.Days, ResourceSet.Empty));
    }

    /// <summary>
    /// Sends the town's caravan for everything stored at an own resource provider (ADR-079, TOWN-9). It costs
    /// <see cref="CaravanRules.ResourceCaravanCost"/>, refunded with the cargo put back when the caravan has to return.
    /// </summary>
    internal void Fetch(PlayerId player, MapObjectId townId, MapObjectId providerId)
    {
        var town = OwnTown(player, townId);
        var provider = state.FindObject(providerId) as ResourceProvider ?? throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-provider",
            ("object", providerId)));
        Refuse(CaravanRules.CheckFetch(state, town, provider));

        var route = CaravanRules.RouteBetween(state, provider, town, out _)!;
        economy.Spend(player, CaravanRules.ResourceCaravanCost);

        var cargo = provider.Stored;
        provider.Stored = ResourceSet.Empty;
        events.Publish(new ProviderStockChanged(provider.Id, ResourceSet.Empty));
        Dispatch(new Caravan(state.NextCaravanId(), player, provider.Id, town.Id, "", 0, route.Days, CaravanRules.ResourceCaravanCost, cargo));
    }

    /// <summary>Start of the owner's turn: every caravan of theirs checks its route, travels a day and may arrive.</summary>
    internal void Advance(PlayerId player)
    {
        foreach (var caravan in state.Caravans.Where(c => c.Owner == player).OrderBy(c => c.Id).ToList())
        {
            if (state.FindObject(caravan.Destination) is not Town { Owner: { } owner } destination || owner != player)
            {
                Lose(caravan, KeyedLine.Of("caravan.lost.destination"));
                continue;
            }

            if (caravan.DaysLeft > 0)
            {
                if (state.FindObject(caravan.Source) is not { } source)
                {
                    Lose(caravan, KeyedLine.Of("caravan.lost.source"));
                    continue;
                }

                var distance = state.LegacyTravel
                    ? CaravanRules.FindRoute(state, player, source.VisitPosition, destination.VisitPosition)?.Cost
                    : CaravanRules.Distance(state, player, source.VisitPosition, destination.VisitPosition);
                if (distance is not { } cost)
                {
                    GoBack(caravan);
                    continue;
                }

                var remaining = state.LegacyTravel ? caravan.DaysLeft : Math.Max(caravan.DaysLeft, CaravanRules.Days(cost) - caravan.DaysTravelled);
                if (remaining > 1)
                {
                    state.ReplaceCaravan(caravan, caravan with { DaysLeft = remaining - 1, DaysTravelled = caravan.DaysTravelled + 1 });
                    continue;
                }
            }

            if (caravan.Cargo is { } cargo)
            {
                state.RemoveCaravan(caravan);
                economy.Grant(player, cargo);
                events.Publish(new CaravanArrived(caravan.Id, destination.Id, "", 0, cargo));
                continue;
            }

            // Arriving; with no free slot it waits at the gates until there is one.
            if (destination.Garrison.TryAdd(new CreatureStack(caravan.Creature, caravan.Count)))
            {
                state.RemoveCaravan(caravan);
                events.Publish(new GarrisonChanged(destination.Id, destination.Garrison.Slots.ToList()));
                events.Publish(new CaravanArrived(caravan.Id, destination.Id, caravan.Creature, caravan.Count));
            }
            else if (caravan.DaysLeft != 0)
            {
                state.ReplaceCaravan(caravan, caravan with { DaysLeft = 0 });
            }
        }
    }

    private void Dispatch(Caravan caravan)
    {
        state.AddCaravan(caravan);
        events.Publish(new CaravanDispatched(
            caravan.Id, caravan.Owner, caravan.Source, caravan.Destination, caravan.Creature, caravan.Count, caravan.DaysLeft, caravan.Cargo));
    }

    /// <summary>
    /// The route is blocked: creatures go back to a dwelling (with the price refunded) or a town's garrison; resources go back to their
    /// provider while the owner still holds it, with the caravan's price refunded.
    /// </summary>
    private void GoBack(Caravan caravan)
    {
        state.RemoveCaravan(caravan);
        switch (state.FindObject(caravan.Source))
        {
            case ResourceProvider provider when caravan.Cargo is { } cargo && provider.Owner == caravan.Owner:
                provider.Stored += cargo;
                events.Publish(new ProviderStockChanged(provider.Id, provider.Stored));
                economy.Grant(caravan.Owner, caravan.Paid);
                events.Publish(new CaravanReturned(caravan.Id, provider.Id, "", 0, cargo));
                break;
            case ResourceProvider:
                events.Publish(new CaravanLost(caravan.Id, caravan.Destination, "", 0, KeyedLine.Of("caravan.lost.way-back"), caravan.Cargo));
                break;
            case CreatureDwelling dwelling:
                dwelling.Available = (dwelling.Available ?? 0) + caravan.Count;
                events.Publish(new DwellingCreaturesGrew(dwelling.Id, dwelling.Available.Value));
                economy.Grant(caravan.Owner, caravan.Paid);
                events.Publish(new CaravanReturned(caravan.Id, dwelling.Id, caravan.Creature, caravan.Count));
                break;
            case Town { Owner: { } owner } town when owner == caravan.Owner && town.Garrison.TryAdd(new CreatureStack(caravan.Creature, caravan.Count)):
                events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
                events.Publish(new CaravanReturned(caravan.Id, town.Id, caravan.Creature, caravan.Count));
                break;
            default:
                events.Publish(new CaravanLost(caravan.Id, caravan.Destination, caravan.Creature, caravan.Count, KeyedLine.Of("caravan.lost.way-back")));
                break;
        }
    }

    private void Lose(Caravan caravan, KeyedLine reason)
    {
        state.RemoveCaravan(caravan);
        events.Publish(new CaravanLost(caravan.Id, caravan.Destination, caravan.Creature, caravan.Count, reason, caravan.Cargo));
    }

    private Town OwnTown(PlayerId player, MapObjectId id)
    {
        if (state.FindObject(id) is not Town town || town.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.town-not-own", ("town", id)));
        }

        NothingPending(state);

        return town;
    }
}
