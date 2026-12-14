using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Domain.Towns;

/// <summary>Current siege defences, the next upgrade's gains and the army defending the town.</summary>
public sealed record FortOverview(
    int Level, IReadOnlyList<string> Defences, BuildingLevel? Next, IReadOnlyList<string> Gains,
    int Growth, int NextGrowth, long Strength, SiegeBonus Siege, bool FullyBuilt)
{
    public static FortOverview For(GameState state, Town town)
    {
        var level = town.Level(BuiltInBuildings.Fort);
        var lines = FortDefences.Lines(town, level);
        var next = TownRules.NextLevel(state, town, BuiltInBuildings.Fort);
        var gains = next is null ? [] : FortDefences.Lines(town, next.Level).Except(lines).ToArray();
        var strength = town.Garrison.Stacks.Sum(s => (long)s.Stack.Count * state.Creatures.Get(s.Stack.Creature).FightValue);
        return new(level, lines, next, gains, TownRules.GrowthBonusPercent(level), TownRules.GrowthBonusPercent(next?.Level ?? level),
            strength, UniqueBuildings.SiegeOf(town), next is null && TownRules.Buildings(state, town).MaxLevel(BuiltInBuildings.Fort) > 0);
    }
}
