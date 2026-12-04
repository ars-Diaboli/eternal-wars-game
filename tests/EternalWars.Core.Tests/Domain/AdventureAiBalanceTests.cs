using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The adventure AI's balance rules of ADR-475: a sure win over an enemy hero worth a dear loss, a player whose days to retake a town run,
/// a guard left in a town while an enemy is in sight, and a player with no hero hiring one.
/// </summary>
public class AdventureAiBalanceTests
{
    private static AdventureAi Ai(GameSession session, AiWeights? weights = null) => new(session, controlHumanSlots: true, weights);

    [Theory]
    [InlineData(0.8, true)]
    [InlineData(0, false)] // the rule before ADR-475: at most FightLoss of its own army
    public void AnEnemyHero_ItBeatsEveryTime_IsAttacked_ThoughTheWinCostsMoreThanHalfItsArmy(double tradeShare, bool attacks)
    {
        // 80 footmen against a horde of 74 (the AI reckons a horde, 50–99, as 74: ADR-125): won every time at more than half the army, less
        // than 0.8 of what the enemy loses.
        var state = Create("A...B");
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 80));
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 74));
        var session = Start(state);
        var weights = AiWeights.Default with { HeroTradeShare = tradeShare };
        var fight = new BattleEstimator(state).Fight(state.GetHero(A), Army.Of(new CreatureStack(BuiltInCreatures.Footman, 74)));
        Assert.True(fight.AlwaysWins);
        Assert.InRange(fight.LossFraction, weights.FightLoss, 0.8 * 74 / 80);

        var ai = Ai(session, weights);
        ai.PlayTurn();

        Assert.Equal(attacks, !state.Heroes.Any(h => h.Id == B));
        Assert.Equal(0, ai.Refused);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AHeroHoldingItsTown_LeavesItOnlyToBeatAnEnemyHeroItReachesToday(bool weakHeroNear)
    {
        // Red's horde of footmen (taken for 74: ADR-125) threatens the town: the garrison (40) alone cannot hold it, with the hero (70) it can,
        // so the hero holds it and the pile waits. Red's weak second hero within today's reach is beaten all the same, being worth more than the
        // town here (the town's worth lowered to 1000): out there the hero still holds against the footmen.
        var state = Create(
            "....................", "....................", "....................", "....................", "....................", "....................",
            "...A............B...", "....................", "....................", "....................");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 0);
        town.LastBuilt = state.Date;
        town.Garrison.Set(0, new CreatureStack(BuiltInCreatures.Footman, 40));
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 70));
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 74));
        var weak = new HeroId(4);
        if (weakHeroNear)
        {
            state.AddHero(new Hero(weak, "Delta", Red, new MapPosition(8, 7), Army.Of(new CreatureStack(BuiltInCreatures.Footman, 3))));
        }

        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 3, 9);
        var session = Start(state);

        var ai = Ai(session, AiWeights.Default with { DefendTownValue = 1000 });
        ai.PlayTurn();

        Assert.DoesNotContain(state.Heroes, h => h.Id == weak);
        Assert.Equal(town.VisitPosition, state.GetHero(A).Position); // back home after the fight
        Assert.Contains(state.Objects, o => o is ResourcePile);
        Assert.Equal(0, ai.Refused);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APlayerWhoseDaysToRetakeATownRun_GoesForATown_InReachOfAStrongerEnemy(bool townless)
    {
        // Red's empty town lies in reach of Red's champions, too strong for Blue's hero: Blue keeps away, unless it has no town of its own
        // left, when it is lost anyway without one.
        var state = Create(
            "........................", "........................", "........................", "........................",
            "........................", "........................", "A.......................", "..........B.............");
        var town = AddTown(state, TownIds.Haven, 4, 0, Red);
        town.LastBuilt = state.Date;
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 30));
        var session = Start(state);
        if (townless)
        {
            state.GetPlayer(Blue).HadTown = true;
            state.GetPlayer(Blue).TownlessSince = state.Date;
        }

        var ai = Ai(session);
        ai.PlayTurn();

        Assert.Equal(townless ? Blue : Red, town.Owner);
        Assert.Equal(0, ai.Refused);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(1, false)]
    public void AHeroTakingTheGarrison_LeavesAGuardThatHoldsTheTownAgainstTheEnemyInSight_WhenItCanSpareIt(int heroFootmen, bool guarded)
    {
        // Red's horde of footmen (taken for 74, 3330 power: ADR-125) is in sight, too far to reach the town. Of the garrison (20 footmen, 60
        // pikemen, a champion) the hero takes the strongest stacks and leaves the weakest that hold the town against the footmen (0.8 of their
        // power), when what it takes still makes 1.5 times their power; a hero that cannot spare them leaves only the weakest stack.
        var state = Create(
            "........................................", "........................................", "........................................",
            "........................................", "........................................", "........................................",
            "...A....................................", "...................................B....");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.LastBuilt = state.Date;
        town.Garrison.Set(0, new CreatureStack(BuiltInCreatures.Footman, 20));
        town.Garrison.Set(1, new CreatureStack(BuiltInCreatures.Pikeman, 60));
        town.Garrison.Set(2, new CreatureStack(BuiltInCreatures.Champion, 1));
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, heroFootmen));
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 74));
        var session = Start(state);

        var ai = Ai(session);
        ai.PlayTurn();

        Assert.Equal(guarded ? new[] { BuiltInCreatures.Footman, BuiltInCreatures.Pikeman } : [BuiltInCreatures.Footman],
            town.Garrison.Stacks.Select(s => s.Stack.Creature.Value).Order());
        Assert.Contains(state.GetHero(A).Army.Stacks, s => s.Stack.Creature == BuiltInCreatures.Champion); // the strongest goes with the hero
        Assert.Equal(0, ai.Refused);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APlayerWithNoHero_SellsItsStockForAHero(bool marketplace)
    {
        // 500 gold short of a hero: 20 ore sell for it at one marketplace (25 gold a unit); the stock it keeps for buildings is no reason to stay
        // without a hero.
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "..........", ".........B");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Marketplace, marketplace ? 1 : 0);
        town.LastBuilt = state.Date;
        var session = Start(state);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: TavernRules.HeroCost.Gold - 500, Ore: 25);

        var ai = Ai(session);
        ai.PlayTurn();

        Assert.Equal(marketplace, state.HeroesOf(Blue).Any());
        Assert.Equal(marketplace ? 5 : 25, state.GetPlayer(Blue).Resources.Ore);
        Assert.Equal(0, ai.Refused);
    }

    [Fact]
    public void APlayerWithNoHero_BuildsATavernFirst()
    {
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "..........", ".........B");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 0);
        var session = Start(state);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 20_000, Lumber: 50, Ore: 50);

        var ai = Ai(session);
        ai.PlayTurn();

        Assert.Equal(1, town.Level(BuiltInBuildings.Tavern));
        Assert.Equal(0, ai.Refused);
    }
}
