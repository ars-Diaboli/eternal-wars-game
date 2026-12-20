using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Decisions;

/// <summary>
/// One hero of an exchange as it stood when the exchange opened (HXS-5, ADR-407): its army, war machines, and the artifacts it wore (in paper-doll
/// order) and carried. A garrison hero's army is its town's garrison (<paramref name="Garrison"/>, ADR-112). <c>RevertExchangeCommand</c> puts the
/// hero back so.
/// </summary>
public sealed record ExchangeSide(
    HeroId Hero, MapObjectId? Garrison, IReadOnlyList<CreatureStack?> Army, IReadOnlyList<WarMachineSlot> Machines, IReadOnlyList<ArtifactId> Worn,
    IReadOnlyList<ArtifactId> Backpack)
{
    /// <summary>The hero as it stands now; <paramref name="garrison"/> is the town whose garrison it leads, if it does.</summary>
    internal static ExchangeSide Of(Hero hero, Towns.Town? garrison) => new(
        hero.Id,
        garrison?.Id,
        [.. (garrison?.Garrison ?? hero.Army).Slots],
        [.. hero.WarMachines.Order()],
        [.. hero.Artifacts.AllWorn.Select(w => w.Id)],
        [.. hero.Artifacts.Backpack]);

    /// <summary>The whole army or every stack of the selected creature, including split stacks.</summary>
    public long TroopCount(CreatureId? creature = null) =>
        Army.Sum(stack => stack is not null && (creature is null || stack.Creature == creature) ? (long)stack.Count : 0);

    /// <summary>Whether the hero still stands as it did: the same stacks in the same slots, machines, worn artifacts and backpack, in order.</summary>
    public bool Matches(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var now = Of(state.GetHero(Hero), Town(state));
        return Equals(now);
    }

    /// <summary>The army the hero commands in the exchange: its own, or its town's garrison.</summary>
    internal Army ArmyIn(GameState state) => Town(state)?.Garrison ?? state.GetHero(Hero).Army;

    /// <summary>Whether the hero wears and carries what it did, in order.</summary>
    internal bool ArtifactsMatch(GameState state)
    {
        var hero = state.GetHero(Hero);
        return hero.Artifacts.AllWorn.Select(w => w.Id).SequenceEqual(Worn) && hero.Artifacts.Backpack.SequenceEqual(Backpack);
    }

    /// <summary>Puts the hero back as it was; the caller announces the change.</summary>
    internal void Restore(GameState state)
    {
        var hero = state.GetHero(Hero);
        var army = ArmyIn(state);
        for (var slot = 0; slot < Armies.Army.SlotCount; slot++)
        {
            army.Set(slot, Army[slot]);
        }

        hero.SetWarMachines(Machines);
        hero.Artifacts.ReplaceWith(Worn, Backpack, state.Artifacts);
    }

    private Towns.Town? Town(GameState state) => Garrison is { } id ? (Towns.Town)state.GetObject(id) : null;

    public bool Equals(ExchangeSide? other) =>
        other is not null && Hero == other.Hero && Garrison == other.Garrison && Army.SequenceEqual(other.Army) && Machines.SequenceEqual(other.Machines)
        && Worn.SequenceEqual(other.Worn) && Backpack.SequenceEqual(other.Backpack);

    public override int GetHashCode() => HashCode.Combine(Hero, Garrison, Army.Count(s => s is not null), Machines.Count, Worn.Count, Backpack.Count);

    public override string ToString() =>
        $"ExchangeSide {{ Hero = {Hero}, Garrison = {Garrison}, Army = {string.Join(" | ", Army)}, Machines = {string.Join(" | ", Machines)}, " +
        $"Worn = {string.Join(" | ", Worn)}, Backpack = {string.Join(" | ", Backpack)} }}";
}
