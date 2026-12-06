using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// What a hired hero brings (ADR-499, <see cref="TavernRules.StarterArmy"/>): troops worth about the same for every roster hero, its
/// preferred creature for half of it and its town's tier-1 creature for the rest.
/// </summary>
public class StarterArmyTests
{
    private static int Worth(GameState state, IEnumerable<CreatureStack> army) => army.Sum(s => s.Count * state.Creatures.Get(s.Creature).FightValue);

    [Fact]
    public void EveryRosterHero_BringsAboutTheSameWorth_AtMostTheStarterWorth()
    {
        var state = Create("A.B");
        var worths = state.HeroRoster.Standard.Select(h => Worth(state, TavernRules.StarterArmy(state, h))).ToList();

        Assert.All(worths, w => Assert.InRange(w, TavernRules.StarterWorth * 4 / 5, TavernRules.StarterWorth));
        Assert.True(worths.Max() <= worths.Min() * 5 / 4, $"worth from {worths.Min()} to {worths.Max()}");
    }

    [Fact]
    public void APreferredCreatureOfTierTwoOrThree_ComesFirst_ThenTheTownsTierOneCreature()
    {
        var state = Create("A.B");
        foreach (var hero in state.HeroRoster.Standard.Where(h => state.Creatures.Get(h.PreferredCreature).Tier is 2 or 3))
        {
            var army = TavernRules.StarterArmy(state, hero);
            var filler = state.Creatures.BaseCreaturesOf(hero.Town).First(c => c.Tier == 1 && c.WeeklyGrowth > 0);

            Assert.Equal(2, army.Count);
            Assert.Equal(hero.PreferredCreature, army[0].Creature);
            Assert.InRange(army[0].Count, 1, state.Creatures.Get(hero.PreferredCreature).WeeklyGrowth);
            Assert.Equal(filler.Id, army[1].Creature);
        }
    }

    [Fact]
    public void ATierFourPreferredCreature_IsNotBrought_TheTownsTierOneCreatureIs()
    {
        var state = Create("A.B");
        var hero = state.HeroRoster.Standard.First(h => state.Creatures.Get(h.PreferredCreature).Tier == 4);
        var filler = state.Creatures.BaseCreaturesOf(hero.Town).First(c => c.Tier == 1 && c.WeeklyGrowth > 0);

        var stack = Assert.Single(TavernRules.StarterArmy(state, hero));

        Assert.Equal(filler.Id, stack.Creature);
        Assert.Equal(TavernRules.StarterWorth / filler.FightValue, stack.Count);
    }

    [Fact]
    public void AHeroPreferringItsTownsTierOneCreature_BringsOneStackOfItForTheWholeWorth()
    {
        var state = Create("A.B");
        var hero = state.HeroRoster.Standard.First(h =>
            state.Creatures.BaseCreaturesOf(h.Town).First(c => c.Tier == 1 && c.WeeklyGrowth > 0).Id == h.PreferredCreature);
        var preferred = state.Creatures.Get(hero.PreferredCreature);

        var stack = Assert.Single(TavernRules.StarterArmy(state, hero));

        Assert.Equal(new CreatureStack(preferred.Id, TavernRules.StarterWorth / preferred.FightValue), stack);
    }

    [Fact]
    public void TheTavernSheet_NamesEveryStack()
    {
        var state = Create("A.B");
        var hero = state.HeroRoster.Standard.First(h => TavernRules.StarterArmy(state, h).Count == 2);
        var army = TavernRules.StarterArmy(state, hero);

        var text = TavernRules.StarterArmyText(state, hero);

        Assert.Equal($"{army[0].Count} {state.Creatures.Get(army[0].Creature).Name}, {army[1].Count} {state.Creatures.Get(army[1].Creature).Name}", text);
    }
}
