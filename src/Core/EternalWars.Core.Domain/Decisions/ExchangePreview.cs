using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Decisions;

/// <summary>
/// Both sides after a proposed transfer, with the refusal or the note as the screen writes it. A refused move has no commands and leaves both
/// sides intact.
/// </summary>
public sealed record ExchangePlan(ExchangeSide From, ExchangeSide To, IReadOnlyList<GameCommand> Commands, string? Refusal = null, string? Note = null);

/// <summary>Plans a transfer from the current inventories, including the town army led by a garrison hero. Never changes the game.</summary>
public sealed class ExchangePreview
{
    private readonly GameState _state;
    private readonly Hero _from;
    private readonly Hero _to;
    private readonly PlayerId _player;
    private readonly HeroExchangeDecision _exchange;

    public ExchangePreview(GameState state, HeroExchangeDecision exchange, bool right)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(exchange);
        _state = state;
        _exchange = exchange;
        _player = state.CurrentPlayer.Id;
        _from = state.GetHero(right ? exchange.Hero : exchange.Other);
        _to = state.GetHero(right ? exchange.Other : exchange.Hero);
        From = ExchangeSide.Of(_from, state.GarrisonOf(_from.Id));
        To = ExchangeSide.Of(_to, state.GarrisonOf(_to.Id));
    }

    public ExchangeSide From { get; }
    public ExchangeSide To { get; }

    private ArmyRef ArmyOf(ExchangeSide side) => _exchange.Town is { } town
        ? ArmyRef.OfTown(town, side.Garrison is null ? TownArmy.VisitingHero : TownArmy.Garrison)
        : ArmyRef.OfHero(side.Hero);

    public ExchangePlan Troops(ArmyArrangement move, int slot = 0, int? count = null)
    {
        var from = ArmyOf(From);
        var to = ArmyOf(To);
        var plan = ArmyArrangementPreview.Of(_state, _player, from, slot, move, to, count);
        return plan.Refusal is { } reason ? Refused(reason)
            : new(From with { Army = plan.Army }, To with { Army = plan.Other ?? To.Army },
                [new ArrangeArmyCommand(_player, from, slot, move, to, count)], Note: plan.StayedNote?.Text);
    }

    /// <summary>An explicit target may swap stacks. Check the same move on detached slot arrays, including the last-stack rule.</summary>
    public ExchangePlan Drop(int slot, int target, int? count = null)
    {
        var source = new Army(From.Army);
        var destination = new Army(To.Army);
        try
        {
            ArmyService.Transfer(source, slot, destination, target, count, keepOneStack: From.Garrison is null);
        }
        catch (CommandRefusedException refusal)
        {
            return Refused(refusal.Reason);
        }

        GameCommand command = _exchange.Town is { } town
            ? new MoveTownStackCommand(_player, town, ArmyOf(From).Which, slot, ArmyOf(To).Which, target, count)
            : new MoveStackCommand(_player, From.Hero, slot, To.Hero, target, count);
        return new(From with { Army = source.Slots }, To with { Army = destination.Slots }, [command]);
    }

    /// <summary>The quick transfer puts an item on only in a free slot, just like its badge. Dragging can explicitly replace gear.</summary>
    public ExchangePlan Item(ArtifactId id, bool worn, bool? ontoDoll = null)
    {
        var source = (worn ? From.Worn : From.Backpack).ToList();
        if (!source.Remove(id))
        {
            return Refused(KeyedLine.Of("exchange.item-moved"));
        }

        var fit = ArtifactWearPreview.Of(_state, _to, id, fromOtherHero: true);
        var wear = ontoDoll ?? (fit.CanWear && fit.TakesOff is null);
        if (wear && fit.Refusal is { } denied)
        {
            return Refused(denied);
        }

        if (!wear && ExchangeTransferPreview.RoomRefusal(_to, 1) is { } reason)
        {
            return Refused(reason);
        }

        return new(worn ? From with { Worn = source } : From with { Backpack = source },
            wear ? Equipped([id], fit.TakesOff) : To with { Backpack = [.. To.Backpack, id] },
            [new GiveArtifactCommand(_player, From.Hero, id, To.Hero, worn, wear)]);
    }

    public ExchangePlan Artifacts(bool swapWorn = false)
    {
        var kind = swapWorn ? ArtifactTransfer.SwapWorn : ArtifactTransfer.All;
        if (ExchangeTransferPreview.Artifacts(_state, _player, From.Hero, To.Hero, kind) is { } reason)
        {
            return Refused(reason);
        }

        var command = new TransferArtifactsCommand(_player, From.Hero, To.Hero, kind);
        if (swapWorn)
        {
            return new(From with { Worn = To.Worn }, To with { Worn = From.Worn }, [command]);
        }

        var (wear, carry) = ExchangeTransferPreview.PlanGiveAll(_state.Artifacts, _from, _to);
        return new(From with { Worn = [], Backpack = [] },
            Equipped(wear.Select(a => a.Id)) with { Backpack = [.. To.Backpack, .. carry] }, [command]);
    }

    public ExchangePlan Machines()
    {
        if (ExchangeTransferPreview.Machines(_state, _player, From.Hero, To.Hero) is { } reason)
        {
            return Refused(reason);
        }

        return new(From with { Machines = [.. From.Machines.Intersect(To.Machines)] },
            To with { Machines = [.. To.Machines.Union(From.Machines).Order()] },
            [new GiveWarMachinesCommand(_player, From.Hero, To.Hero)]);
    }

    /// <summary>Each category that can move goes across independently. The rest stay with their reasons.</summary>
    public ExchangePlan All()
    {
        var army = Troops(ArmyArrangement.GiveAll);
        var machines = Machines();
        var artifacts = Artifacts();
        var parts = new[] { army, machines, artifacts };
        var commands = parts.SelectMany(p => p.Commands).ToList();
        var notes = string.Join(' ', parts.Select(p => p.Refusal ?? p.Note).OfType<string>());
        return commands.Count == 0 ? new(From, To, [], notes)
            : new(artifacts.From with { Army = army.From.Army, Machines = machines.From.Machines },
                artifacts.To with { Army = army.To.Army, Machines = machines.To.Machines },
                commands, Note: notes.Length == 0 ? null : notes);
    }

    private ExchangeSide Equipped(IEnumerable<ArtifactId> added, ArtifactId? displaced = null)
    {
        var kept = To.Worn.ToList();
        var pack = To.Backpack.ToList();
        if (displaced is { } off)
        {
            kept.Remove(off);
            pack.Add(off);
        }

        var after = new HeroArtifacts();
        after.ReplaceWith(kept.Concat(added), [], _state.Artifacts);
        return To with { Worn = [.. after.AllWorn.Select(w => w.Id)], Backpack = pack };
    }

    private ExchangePlan Refused(KeyedLine reason) => new(From, To, [], reason.Text);
}
