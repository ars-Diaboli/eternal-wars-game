using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using static EternalWars.Core.Domain.Commands.CommandGuard;

namespace EternalWars.Core.Domain.Towns;

/// <summary>Which army of a town a stack command means: the garrison or the own hero standing on the entrance.</summary>
public enum TownArmy
{
    Garrison,
    VisitingHero,
}

/// <summary>
/// Towns on the owner's turn (ADR-046, HoMM3-style): one building a day, dwellings by the 7-of-9 rule (ADR-030), the tavern, the blacksmith
/// and the spell book, the garrison hero, governors and the town's name. The commands on the town's armies are <see cref="TownArmyService"/>'s,
/// what the calendar does to towns <see cref="TownCalendar"/>'s (ADR-457); hero arrivals and captures are <see cref="TownVisitService"/>'s.
/// </summary>
public sealed class TownService(GameState state, IEventPublisher events, EconomyService economy, TownVisitService visits, HeroRecruitment recruits)
{
    private readonly TownConstruction _construction = new(state, events, visits);

    internal void Build(PlayerId player, MapObjectId townId, Common.BuildingId building)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckBuild(state, town, building));

        var level = TownRules.NextLevel(state, town, building)!;
        economy.Spend(player, TownRules.BuildCost(state, town, level));
        town.LastBuilt = state.Date;
        town.LastBuiltName = KeyedLine.Written(level.Name);
        town.LastBuiltPlot = building.Value;
        _construction.Raise(town, building, level.Level);
    }

    internal void BuildDwelling(PlayerId player, MapObjectId townId, Common.CreatureId line)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckDwelling(state, town, line));

        var definition = state.Creatures.Get(line);
        var level = TownRules.NextDwellingLevel(state, town, definition)!;
        economy.Spend(player, TownRules.BuildCost(state, town, level));
        town.LastBuilt = state.Date;
        town.LastBuiltName = KeyedLine.Of(level.Level == 1 ? Texts.Key("town.built.dwelling") : Texts.Key("town.built.dwelling-upgrade"),
            ("creature", definition.Name));
        town.LastBuiltPlot = TownOverview.DwellingPlot(line);
        _construction.RaiseDwelling(town, definition, level.Level);
    }

    /// <summary>Renames an own town (ADR-296, <see cref="TownRules.CheckName"/>).</summary>
    internal void Rename(PlayerId player, MapObjectId townId, string name)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckName(name));
        if (name.Trim() == town.Name)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.town-name.same", ("town", town.Name)), changesNothing: true); // nothing to log (ADR-525)
        }

        town.Rename(name);
        events.Publish(new TownRenamed(town.Id, town.Name));
    }

    /// <summary>The visiting hero buys a war machine at the town's blacksmith (ADR-056).</summary>
    internal void BuyWarMachine(PlayerId player, MapObjectId townId, Battles.WarMachineSlot slot)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckBuyWarMachine(state, town, slot));

        var hero = TownRules.VisitingHero(state, town)!;
        economy.Spend(player, Battles.WarMachines.Cost(slot));
        hero.AddWarMachine(slot);
        events.Publish(new WarMachineBought(town.Id, hero.Id, slot));
    }

    /// <summary>The visiting hero buys a spell book in the town's mage guild and learns what the guild teaches it (ADR-071, ADR-110).</summary>
    internal void BuySpellBook(PlayerId player, MapObjectId townId)
    {
        var town = OwnTown(state, player, townId);
        Refuse(Magic.MagicRules.CheckBuySpellBook(state, town));

        var hero = TownRules.VisitingHero(state, town)!;
        economy.Spend(player, Magic.MagicRules.SpellBookCost);
        hero.HasSpellBook = true;
        events.Publish(new SpellBookBought(town.Id, hero.Id));
        visits.Visit(hero, town);
    }

    /// <summary>The visiting hero moves into the garrison (ADR-112): its stacks join the garrison's, and it leaves the map.</summary>
    internal void EnterGarrison(PlayerId player, MapObjectId townId)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckEnterGarrison(state, town));

        var hero = TownRules.VisitingHero(state, town)!;
        var merged = TownRules.Merged(town.Garrison, hero.Army)!;
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            town.Garrison.Set(slot, merged[slot]);
            hero.Army.Set(slot, null);
        }

        state.RemoveHero(hero);
        town.GarrisonHero = hero;
        events.Publish(new HeroEnteredGarrison(town.Id, hero.Id));
        events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
    }

    /// <summary>The garrison hero comes out onto the entrance and leads the whole garrison as its army (ADR-112, HoMM3).</summary>
    internal void LeaveGarrison(PlayerId player, MapObjectId townId)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckLeaveGarrison(state, town));

        var hero = town.GarrisonHero!;
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            hero.Army.Set(slot, town.Garrison[slot]);
            town.Garrison.Set(slot, null);
        }

        town.GarrisonHero = null;
        hero.Position = town.VisitPosition;
        hero.MaxMovementPoints = MovementAllowance.Daily(state, hero);
        hero.MovementPoints = Math.Min(hero.MovementPoints, hero.MaxMovementPoints);
        state.AddHero(hero);
        events.Publish(new HeroLeftGarrison(town.Id, hero.Id, hero.Position));
        events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
        events.Publish(ArmyChanged.Of(hero));
    }

    /// <summary>
    /// The garrison hero and the visiting hero change places (ADR-294): each keeps its own troops, so the garrison hero comes out leading the
    /// garrison and the visiting hero's army becomes the garrison.
    /// </summary>
    internal void SwapHeroes(PlayerId player, MapObjectId townId)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TownRules.CheckSwapHeroes(state, town));

        var entering = TownRules.VisitingHero(state, town)!;
        var leaving = town.GarrisonHero!;
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            leaving.Army.Set(slot, town.Garrison[slot]);
            town.Garrison.Set(slot, entering.Army[slot]);
            entering.Army.Set(slot, null);
        }

        state.RemoveHero(entering);
        town.GarrisonHero = entering;
        leaving.Position = town.VisitPosition;
        leaving.MaxMovementPoints = MovementAllowance.Daily(state, leaving);
        leaving.MovementPoints = Math.Min(leaving.MovementPoints, leaving.MaxMovementPoints);
        state.AddHero(leaving);
        events.Publish(new HeroEnteredGarrison(town.Id, entering.Id));
        events.Publish(new HeroLeftGarrison(town.Id, leaving.Id, leaving.Position));
        events.Publish(new GarrisonChanged(town.Id, town.Garrison.Slots.ToList()));
        events.Publish(ArmyChanged.Of(entering));
        events.Publish(ArmyChanged.Of(leaving));
    }

    /// <summary>The owner appoints one of its heroes governor of the town; the hero leaves any other town it governed.</summary>
    internal void AppointGovernor(PlayerId player, MapObjectId townId, HeroId heroId)
    {
        var town = OwnTown(state, player, townId);
        var hero = (state.MapHero(heroId) is { } own && own.Owner == player ? own
            : null) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-own", ("hero", heroId)));
        Refuse(StewardshipRules.CheckAppoint(state, town, hero));
        visits.SetGovernor(town, hero);
    }

    /// <summary>The owner dismisses the town's governor.</summary>
    internal void DismissGovernor(PlayerId player, MapObjectId townId)
    {
        var town = OwnTown(state, player, townId);
        if (StewardshipRules.GovernorOf(state, town) is null)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.governor.none", ("town", town.Name)));
        }

        visits.SetGovernor(town, null);
    }

    internal void HireHero(PlayerId player, MapObjectId townId, HeroTypeId heroId)
    {
        var town = OwnTown(state, player, townId);
        Refuse(TavernRules.CheckHire(state, town, heroId));

        economy.Spend(player, TavernRules.HeroCost);
        var definition = state.HeroRoster.Get(heroId);

        // A retired hero comes back as it left (ADR-081): level, skills, artifacts, machines, and the army a surrender kept.
        var hero = TavernRules.Returning(state, player, heroId) is { } returning
            ? recruits.Return(returning, town.VisitPosition, definition)
            : recruits.Join(player, town.VisitPosition, definition, hired: true, movesToday: true);
        events.Publish(new HeroHired(town.Id, hero.Id, heroId));
        events.Publish(ArmyChanged.Of(hero));
        visits.Visit(hero, town);
    }

    /// <summary>An own town, with no question waiting; <paramref name="exchangeAllowed"/>: but the town's own exchange (HXS-6).</summary>
    internal static Town OwnTown(GameState state, PlayerId player, MapObjectId townId, bool exchangeAllowed = false)
    {
        if (state.FindObject(townId) is not Town town)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-town", ("town", townId)));
        }

        if (town.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.town-not-owned", ("town", town.Name), ("player", player)));
        }

        NothingPending(state, pending => exchangeAllowed && pending is HeroExchangeDecision exchange && exchange.Town == town.Id);

        return town;
    }
}
