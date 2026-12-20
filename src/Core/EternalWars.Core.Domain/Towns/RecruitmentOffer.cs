using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Towns;

/// <summary>Stock and unit price before choosing a quantity. Next Monday's growth excludes the still unknown week event.</summary>
public sealed record RecruitmentOffer(CreatureDefinition Creature, int Available, int NextGrowth, ResourceSet Each)
{
    /// <summary>Base and upgraded recruits draw from the same dwelling, even when their prices differ.</summary>
    public static RecruitmentOffer InTown(GameState state, Town town, CreatureDefinition creature)
    {
        var line = state.Creatures.Get(state.Creatures.BaseOf(creature.Id));
        return new(creature, town.AvailableOf(line.Id), town.DwellingLevel(line.Id) == 0 ? 0 : TownRules.NextWeekGrowth(state, town, line),
            TownRules.CreatureCost(state, town, creature));
    }

    /// <summary>The visiting hero's discount applies only to recruits joining that hero directly.</summary>
    public static RecruitmentOffer AtDwelling(GameState state, CreatureDwelling dwelling, Hero visitor) =>
        FromDwelling(state, dwelling, visitor.SkillLevelOf(BuiltInSkills.Stewardship));

    /// <summary>The destination governor sets the price, but the external dwelling supplies the stock and growth.</summary>
    public static RecruitmentOffer ByCaravan(GameState state, CreatureDwelling dwelling, Town destination) =>
        FromDwelling(state, dwelling, StewardshipRules.LevelIn(state, destination));

    private static RecruitmentOffer FromDwelling(GameState state, CreatureDwelling dwelling, SkillLevel level)
    {
        var creature = state.Creatures.Get(dwelling.Creature);
        return new(creature, dwelling.Available ?? 0, creature.GrowthIn(state.Date.NextMonday), StewardshipRules.DiscountCreatures(creature.Cost, level));
    }
}
