using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>
/// Why the exchange's moves of everything at once (ADR-407) would be refused now: <see cref="Commands.TransferArtifactsCommand"/> and
/// <see cref="Commands.GiveWarMachinesCommand"/>. The rules refuse with these very checks, and the exchange screen's spine greys its buttons with them.
/// Null: the command would be taken.
/// </summary>
public static class ExchangeTransferPreview
{
    /// <summary>Why <paramref name="player"/> cannot move <paramref name="kind"/> from <paramref name="from"/> to <paramref name="to"/> now, or null.</summary>
    public static KeyedLine? Artifacts(GameState state, PlayerId player, HeroId from, HeroId to, ArtifactTransfer kind)
    {
        ArgumentNullException.ThrowIfNull(state);
        return ArtifactPair(state, player, from, to) ?? Refusal(state.Artifacts, state.GetHero(from), state.GetHero(to), kind);
    }

    /// <summary>Why <paramref name="player"/> cannot give every machine <paramref name="to"/> lacks from <paramref name="from"/> now, or null.</summary>
    public static KeyedLine? Machines(GameState state, PlayerId player, HeroId from, HeroId to)
    {
        ArgumentNullException.ThrowIfNull(state);
        return MachinePair(state, player, from, to) ?? MachinesRefusal(state.GetHero(from), state.GetHero(to));
    }

    /// <summary>
    /// Two own heroes whose exchange is open may trade artifacts: a garrison hero too (ADR-112), in its town's exchange (HXS-6). Any other question
    /// stops them.
    /// </summary>
    internal static KeyedLine? ArtifactPair(GameState state, PlayerId player, HeroId fromId, HeroId toId)
    {
        var from = state.GetHero(fromId);
        if (from.Owner != player)
        {
            return KeyedLine.Of("refusal.hero-not-owned", ("hero", from.Name), ("player", player));
        }

        if (state.PendingDecision is not null and not HeroExchangeDecision)
        {
            return CommandGuard.DecisionPending;
        }

        var to = state.GetHero(toId);
        if (to.Owner != player)
        {
            return KeyedLine.Of("refusal.hero-not-owned", ("hero", to.Name), ("player", player));
        }

        if (from == to)
        {
            return KeyedLine.Of("refusal.artifact.to-itself");
        }

        return IsOpen(state, from.Id, to.Id) ? null : KeyedLine.Of("refusal.artifact.exchange-closed");
    }

    /// <summary>Two own heroes whose exchange is open may trade war machines (a garrison hero in its town's exchange too, HXS-6).</summary>
    internal static KeyedLine? MachinePair(GameState state, PlayerId player, HeroId fromId, HeroId toId)
    {
        var (from, to) = (state.GetHero(fromId), state.GetHero(toId));
        if (from.Owner != player || to.Owner != player)
        {
            return KeyedLine.Of("refusal.heroes-not-own");
        }

        return from != to && IsOpen(state, from.Id, to.Id) ? null : KeyedLine.Of("refusal.machine.exchange-closed");
    }

    /// <summary>What the two heroes hold allows the transfer: something to move, and room in the receiver's backpack for what it carries.</summary>
    internal static KeyedLine? Refusal(ArtifactCatalog catalog, Hero from, Hero to, ArtifactTransfer kind)
    {
        switch (kind)
        {
            case ArtifactTransfer.All:
                var (wear, carry) = PlanGiveAll(catalog, from, to);
                return wear.Count + carry.Count == 0 ? KeyedLine.Of("refusal.artifact.none-to-give", ("hero", from.Name)) : RoomRefusal(to, carry.Count);
            case ArtifactTransfer.Backpack:
                return from.Artifacts.Backpack.Count == 0 ? KeyedLine.Of("refusal.artifact.carries-nothing", ("hero", from.Name))
                    : RoomRefusal(to, from.Artifacts.Backpack.Count);
            case ArtifactTransfer.SwapWorn:
                return !from.Artifacts.AllWorn.Any() && !to.Artifacts.AllWorn.Any()
                    ? KeyedLine.Of("refusal.artifact.neither-wears", ("first", from.Name), ("second", to.Name))
                    : from.Artifacts.AllWorn.SequenceEqual(to.Artifacts.AllWorn)
                        ? KeyedLine.Of("refusal.artifact.wear-the-same", ("first", from.Name), ("second", to.Name)) // ADR-525
                    : null;
            default:
                return KeyedLine.Of("refusal.artifact.unknown-transfer", ("kind", kind));
        }
    }

    /// <summary>The receiver has a machine of each slot the giver has.</summary>
    internal static KeyedLine? MachinesRefusal(Hero from, Hero to) =>
        from.WarMachines.Count == 0 ? KeyedLine.Of("refusal.machine.has-none", ("hero", from.Name))
        : from.WarMachines.All(to.WarMachines.Contains) ? KeyedLine.Of("refusal.machine.has-every", ("receiver", to.Name), ("giver", from.Name))
        : null;

    /// <summary>Whether <paramref name="hero"/>'s backpack takes <paramref name="count"/> more artifacts.</summary>
    internal static KeyedLine? RoomRefusal(Hero hero, int count)
    {
        var room = ArtifactSlots.BackpackSize - hero.Artifacts.Backpack.Count;
        return count > room ? KeyedLine.Plural("refusal.artifact.backpack-room", room, ("hero", hero.Name), ("artifacts", count)) : null;
    }

    /// <summary>
    /// "Give all" (HXS-4): the worn artifacts the receiver wears, most valuable first and an assembled relic whole, where its slots (and the slots a
    /// relic blocks) are free; the rest carried after the giver's backpack.
    /// </summary>
    internal static (List<ArtifactDefinition> Wear, List<ArtifactId> Carry) PlanGiveAll(ArtifactCatalog catalog, Hero from, Hero to)
    {
        var free = ArtifactSlots.All.ToDictionary(s => s, to.Artifacts.Free);
        var wear = new List<ArtifactDefinition>();
        var carry = new List<ArtifactId>(from.Artifacts.Backpack);
        foreach (var id in ArtifactValue.BestFirst(catalog, from.Artifacts.AllWorn.Select(w => w.Id)))
        {
            var definition = catalog.Get(id);
            var needs = catalog.BlockedSlots(definition).Append(definition.Slot).GroupBy(s => s).ToList();
            if (needs.All(g => free[g.Key] >= g.Count()))
            {
                needs.ForEach(g => free[g.Key] -= g.Count());
                wear.Add(definition);
            }
            else
            {
                carry.Add(id);
            }
        }

        return (wear, carry);
    }

    private static bool IsOpen(GameState state, HeroId a, HeroId b) =>
        state.PendingDecision is HeroExchangeDecision exchange && ((exchange.Hero == a && exchange.Other == b) || (exchange.Hero == b && exchange.Other == a));
}
