using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>What the hero's own towns are worth to it as targets: defending one, or the troops waiting there (ADR-114, ADR-475).</summary>
internal sealed partial class TargetValuer
{
    /// <summary>The town's lines with creatures waiting, in the order the town buys them (<see cref="Buyable"/>); kept between lists.</summary>
    private (CreatureId Id, int Available, int Tier)[] _waiting = new (CreatureId, int, int)[8];

    /// <summary>
    /// What going to an own town is worth to the hero (0: nothing to do there): defending it when an enemy can reach it, the garrison alone cannot
    /// hold it, nobody of ours is in it and the hero can; else picking up the troops waiting there when they are worth the trip.
    /// </summary>
    public double TownNeed(Hero hero, Town own)
    {
        var power = _ai.ArmyPower(hero.Army);
        var danger = _threats.Danger(hero.Owner, own.VisitPosition);
        if (danger > 0 && !_threats.Holds(_ai.ArmyPower(own.Garrison), danger) && TownRules.VisitingHero(_state, own) is null
            && _threats.Holds(power + _ai.ArmyPower(own.Garrison), danger))
        {
            return _weights.DefendTownValue + (own.Dwellings.Count * _weights.TownDwellingValue);
        }

        // The guard it would leave there is not waiting for it (ADR-475).
        var waiting = _ai.ArmyPower(own.Garrison) - _threats.GuardKept(hero, own.Garrison).Power + Buyable(hero.Owner, own);
        return waiting * 100 > power * _weights.TroopsTripPercent ? _weights.TroopsTripShare * Math.Min(waiting, Math.Max(power, _weights.TroopsTripFloor)) : 0;
    }

    /// <summary>
    /// The army power of the creatures waiting in the town's dwellings that the town would buy for a hero now: only as far as the gold buys them,
    /// or they would call the hero home every day (ADR-114), spent once over the lines, the highest tier first as the town buys, and not the gold
    /// the town keeps back for what it saves for (ADR-475).
    /// </summary>
    private long Buyable(PlayerId owner, Town town)
    {
        var budget = _state.GetPlayer(owner).Resources - new ResourceSet(Gold: _ai.TownReserves.GetValueOrDefault(town.Id));
        var lines = 0;
        foreach (var (id, available) in town.Available)
        {
            if (available > 0)
            {
                Wait(ref lines, (id, available, _state.Creatures.Get(id).Tier));
            }
        }

        long power = 0;
        foreach (var (id, available, _) in _waiting.AsSpan(0, lines))
        {
            var line = _state.Creatures.Get(id);
            var cost = TownRules.CreatureCost(_state, town, line);
            var count = TownRules.MaxAffordable(budget, cost, available);
            budget -= cost * count;
            power += (long)count * line.FightValue;
        }

        return power;
    }

    /// <summary>The own town a town gate should take the hero to: the one it needs most whose entrance is free; null when none is worth it.</summary>
    public (Town Town, double Need)? GateTown(Hero hero) =>
        _state.ObjectsOf<Town>()
            .Where(t => t.Owner == hero.Owner && t.VisitPosition != hero.Position && _state.HeroAt(t.VisitPosition) is null)
            .Select(t => (Town: t, Need: TownNeed(hero, t)))
            .Where(t => t.Need > 0)
            .OrderByDescending(t => t.Need).ThenBy(t => t.Town.Id.Value)
            .Select(t => ((Town, double)?)t)
            .FirstOrDefault();

    /// <summary>Puts a line among the first <paramref name="lines"/> of <see cref="_waiting"/>: the highest tier first, then by id (a stable sort's order).</summary>
    private void Wait(ref int lines, (CreatureId Id, int Available, int Tier) line)
    {
        if (lines == _waiting.Length)
        {
            Array.Resize(ref _waiting, lines * 2);
        }

        var at = lines++;
        for (; at > 0 && Before(line, _waiting[at - 1]); at--)
        {
            _waiting[at] = _waiting[at - 1];
        }

        _waiting[at] = line;

        static bool Before((CreatureId Id, int Available, int Tier) a, (CreatureId Id, int Available, int Tier) b) =>
            a.Tier != b.Tier ? a.Tier > b.Tier : Comparer<string>.Default.Compare(a.Id.Value, b.Id.Value) < 0;
    }
}
