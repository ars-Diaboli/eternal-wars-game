using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Towns;

internal interface IBuildingEffect
{
    BuildingId Id { get; }
    void Apply(TownVisitService visits, Hero hero, Town town, bool night);
}

/// <summary>Construction refreshes visitors through the same effects as arrival and overnight stays.</summary>
internal static class BuildingEffects
{
    private sealed record Bonus(UniqueBuilding Building) : IBuildingEffect
    {
        public BuildingId Id => Building.Id;
        public void Apply(TownVisitService visits, Hero hero, Town town, bool night) => visits.TakeBonus(hero, town, Building);
    }

    private sealed class Lodge : IBuildingEffect
    {
        public BuildingId Id => BuiltInBuildings.WarLodge;
        public void Apply(TownVisitService visits, Hero hero, Town town, bool night) => visits.TeachWarcries(hero, town);
    }

    private sealed class Guild : IBuildingEffect
    {
        public BuildingId Id => BuiltInBuildings.MageGuild;
        public void Apply(TownVisitService visits, Hero hero, Town town, bool night) => visits.TeachGuild(hero, town, night);
    }

    private static readonly IBuildingEffect[] Ordered = [.. UniqueBuildings.All.Select(b => new Bonus(b)), new Lodge(), new Guild()];
    private static readonly Dictionary<BuildingId, IBuildingEffect> ById = Ordered.ToDictionary(effect => effect.Id);

    // Every school changes the guild's offer, including schools supplied by custom town catalogs.
    public static IBuildingEffect? For(BuildingId id) =>
        ById.GetValueOrDefault(BuiltInBuildings.SchoolOf(id) is null ? id : (BuildingId)BuiltInBuildings.MageGuild);

    public static void Visit(TownVisitService visits, GameState state, Hero hero, Town town, bool night)
    {
        // Snapshot eligibility before recording the first visit. Buildings can share a visit scope.
        var effects = Ordered.Where(effect => effect is Bonus bonus
            ? UniqueBuildings.CanTake(state, town, bonus.Building, hero)
            : town.Level(effect.Id) > 0).ToList();
        foreach (var effect in effects)
        {
            effect.Apply(visits, hero, town, night);
        }
    }
}
