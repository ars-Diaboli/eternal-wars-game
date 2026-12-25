using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// What the hero on a map object's entrance does there from its panel: recruiting, buying, upgrading, hiring, sacrificing, taking lessons and
/// moving garrison troops.
/// </summary>
public sealed class ObjectShopService(ObjectInteractionContext context, ProgressionService progression, ArtifactService artifacts, HeroRecruitment recruits)
{
    private Game.GameState State => context.State;

    /// <summary>A hero on a map dwelling's entrance buys creatures into its army, discounted by its own Stewardship (ADR-054).</summary>
    internal void RecruitAtDwelling(PlayerId player, MapObjectId dwellingId, int count)
    {
        var dwelling = State.FindObject(dwellingId) as CreatureDwelling ?? throw new CommandRefusedException(KeyedLine.Of("refusal.not-a-dwelling",
            ("object", dwellingId)));
        CommandGuard.NothingPending(State);

        var hero = State.HeroAt(dwelling.VisitPosition);
        if (hero is null || hero.Owner != player)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-at", ("object", dwelling.Definition.Name)));
        }

        var available = dwelling.Available ?? 0;
        if (count < 1 || count > available)
        {
            throw new CommandRefusedException(KeyedLine.Plural("refusal.creatures-waiting", available));
        }

        var creature = State.Creatures.Get(dwelling.Creature);
        if (!hero.Army.CanAccept(creature.Id))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.no-slot-for", ("hero", hero.Name), ("creature", creature.Name)));
        }

        var price = RecruitmentOffer.AtDwelling(State, dwelling, hero).Each * count;
        context.Economy.Spend(player, price);

        dwelling.Available = available - count;
        hero.Army.TryAdd(new CreatureStack(creature.Id, count));
        context.Events.Publish(new DwellingRecruited(dwelling.Id, hero.Id, creature.Id, count, dwelling.Available.Value));
        context.Events.Publish(ArmyChanged.Of(hero));
    }

    /// <summary>The hero on a hill fort's entrance upgrades one of its stacks of tiers 1–3 for 150 % of the price difference (ADR-068, MAP-11).</summary>
    internal void UpgradeAtHillFort(PlayerId player, MapObjectId fortId, int slot)
    {
        var hero = context.HeroAt<HillFort>(player, fortId, out var fort);
        CommandGuard.Refuse(ObjectShopRules.CheckUpgrade(State, hero, slot));
        var stack = hero.Army[slot]!;
        var upgraded = HillFortRules.UpgradeOf(State.Creatures, stack.Creature)!;
        context.Economy.Spend(player, HillFortRules.Cost(State.Creatures, stack));

        hero.Army.Set(slot, new CreatureStack(upgraded.Id, stack.Count));
        context.Events.Publish(new HillFortUpgraded(fort.Id, hero.Id, slot, stack.Creature, upgraded.Id, stack.Count));
        context.Events.Publish(ArmyChanged.Of(hero));
    }

    /// <summary>The hero on a War Machine Factory's entrance buys a machine it lacks at the blacksmith's price (ADR-068, MAP-13).</summary>
    internal void BuyAtFactory(PlayerId player, MapObjectId factoryId, Battles.WarMachineSlot slot)
    {
        var hero = context.HeroAt<WarMachineFactory>(player, factoryId, out var factory);
        CommandGuard.Refuse(ObjectShopRules.CheckBuyMachine(State, hero, slot));
        context.Economy.Spend(player, Battles.WarMachines.Cost(slot));

        hero.AddWarMachine(slot);
        context.Events.Publish(new WarMachineBought(factory.Id, hero.Id, slot));
    }

    /// <summary>
    /// The owner's hero on a garrison's entrance moves a whole stack between its army and the garrison (ADR-070); the hero keeps at least one
    /// stack, and the stack joins one of the same creature or a free slot.
    /// </summary>
    internal void MoveGarrisonStack(PlayerId player, MapObjectId garrisonId, int slot, bool toGarrison)
    {
        var hero = context.HeroAt<MapGarrison>(player, garrisonId, out var garrison);
        CommandGuard.Refuse(ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, slot, toGarrison));
        var (from, to) = toGarrison ? (hero.Army, garrison.Troops) : (garrison.Troops, hero.Army);
        var stack = from[slot]!;
        from.Set(slot, null);
        to.TryAdd(stack);
        context.Events.Publish(ArmyChanged.Of(hero));
        context.Events.Publish(new GarrisonChanged(garrison.Id, garrison.Troops.Slots.ToList()));
    }

    /// <summary>
    /// The hero on a map tavern's entrance hires one of its offers for its player (ADR-070, ADR-071): the hero limit applies, and the new hero
    /// needs a free cell next to the entrance; it brings a starter army and moves from the player's next turn on.
    /// </summary>
    internal void HireAtMapTavern(PlayerId player, MapObjectId tavernId, HeroTypeId heroId)
    {
        var visitor = context.HeroAt<MapTavern>(player, tavernId, out var tavern);
        CommandGuard.Refuse(ObjectShopRules.CheckHire(State, visitor, tavern, heroId));
        var definition = MapTavernRules.Offers(State, tavern).First(h => h.Id == heroId);
        var arrival = MapTavernRules.Arrival(State, tavern)!.Value;
        context.Economy.Spend(player, TavernRules.HeroCost);

        var hero = recruits.Join(player, arrival, definition, hired: true, movesToday: true); // like a hero hired in a town
        context.Events.Publish(new HeroHired(tavern.Id, hero.Id, definition.Id));
        context.Events.Publish(ArmyChanged.Of(hero));
    }

    /// <summary>The hero on a University's or War Academy's entrance takes one of its lessons for <see cref="SkillSchoolRules.Price"/> (ADR-139).</summary>
    internal void TakeLesson(PlayerId player, MapObjectId schoolId, SkillId skill)
    {
        var hero = context.HeroAt<SkillSchool>(player, schoolId, out var school);
        CommandGuard.Refuse(ObjectShopRules.CheckLesson(State, hero, school, skill));
        context.Economy.Spend(player, SkillSchoolRules.Price);

        hero.Skills.Raise(skill);
        context.Events.Publish(new LessonTaken(school.Id, hero.Id, skill, hero.Skills.Level(skill), SkillSchoolRules.Price));
    }

    /// <summary>The hero on an artifact merchant's entrance buys the artifact of a slot for twice its value (ADR-079, MAP-33).</summary>
    internal void BuyArtifact(PlayerId player, MapObjectId merchantId, int slot)
    {
        var hero = context.HeroAt<ArtifactMerchant>(player, merchantId, out var merchant);
        CommandGuard.Refuse(ObjectShopRules.CheckBuyArtifact(State, hero, merchant, slot));
        var artifact = merchant.Stock[slot]!.Value;
        var price = ArtifactMerchantRules.Price(State.Artifacts.Get(artifact));
        context.Economy.Spend(player, price);

        merchant.Sell(slot);
        artifacts.Grant(hero, artifact, ArtifactSource.Bought);
        context.Events.Publish(new ArtifactBought(merchant.Id, hero.Id, slot, artifact, price));
    }

    /// <summary>The hero on a refugee camp's entrance buys its creatures at the normal price (ADR-079, MAP-30; no Stewardship discount).</summary>
    internal void RecruitAtRefugeeCamp(PlayerId player, MapObjectId campId, int count)
    {
        var hero = context.HeroAt<RefugeeCamp>(player, campId, out var camp);
        CommandGuard.Refuse(ObjectShopRules.CheckRecruitRefugees(State, hero, camp, count));
        var id = camp.Creature!.Value;
        var creature = State.Creatures.Get(id);
        context.Economy.Spend(player, creature.Cost * count);

        camp.Available -= count;
        hero.Army.TryAdd(new CreatureStack(id, count));
        context.Events.Publish(new DwellingRecruited(camp.Id, hero.Id, id, count, camp.Available));
        context.Events.Publish(ArmyChanged.Of(hero));
    }

    /// <summary>
    /// Creatures of an army slot go on the altar for twice their hit points in experience (ADR-079, MAP-29): Darkness and Wild heroes only, and the
    /// hero keeps at least one creature *(choice)*.
    /// </summary>
    internal void SacrificeCreatures(PlayerId player, MapObjectId altarId, int slot, int count)
    {
        var hero = context.HeroAt<SacrificialAltar>(player, altarId, out var altar);
        if (!SacrificeRules.For(ProgressionService.TownOf(State, hero)).HasFlag(SacrificeKind.Creatures))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.no-creatures", ("hero", hero.Name)));
        }

        var stack = (Army.IsValidSlot(slot) ? hero.Army[slot] : null) ?? throw new CommandRefusedException(KeyedLine.Of("refusal.slot-empty"));
        if (count < 1 || count > stack.Count)
        {
            throw new CommandRefusedException(KeyedLine.Plural("refusal.stack-count", stack.Count));
        }

        if (count == hero.Army.Stacks.Sum(s => s.Stack.Count))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.keep-one", ("hero", hero.Name)));
        }

        hero.Army.Set(slot, count == stack.Count ? null : new CreatureStack(stack.Creature, stack.Count - count));
        var experience = SacrificeRules.Experience(State.Creatures.Get(stack.Creature), count);
        context.Events.Publish(ArmyChanged.Of(hero));
        context.Events.Publish(new SacrificeMade(altar.Id, hero.Id, experience, stack.Creature, count));
        progression.GrantExperience(hero, experience);
    }

    /// <summary>An artifact the hero wears or carries goes on the altar for 2000 / 5000 / 10 000 experience by tier (Light and Wild heroes only).</summary>
    internal void SacrificeArtifact(PlayerId player, MapObjectId altarId, Common.ArtifactId artifact)
    {
        var hero = context.HeroAt<SacrificialAltar>(player, altarId, out var altar);
        if (!SacrificeRules.For(ProgressionService.TownOf(State, hero)).HasFlag(SacrificeKind.Artifacts))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.no-artifacts", ("hero", hero.Name)));
        }

        if (!hero.Artifacts.Has(artifact))
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.has-no", ("hero", hero.Name), ("artifact", artifact)));
        }

        if (State.Artifacts.Get(artifact).IsGrail)
        {
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.grail"));
        }

        if (State.Artifacts.Get(artifact).IsAssembled)
        {
            // The altar takes pieces only (ADR-108, ADR-121).
            throw new CommandRefusedException(KeyedLine.Of("refusal.altar.apart-first", ("artifact", State.Artifacts.Get(artifact).Name)));
        }

        artifacts.Remove(hero, artifact);
        var experience = SacrificeRules.Experience(State.Artifacts.Get(artifact));
        context.Events.Publish(new SacrificeMade(altar.Id, hero.Id, experience, Artifact: artifact));
        progression.GrantExperience(hero, experience);
    }
}
