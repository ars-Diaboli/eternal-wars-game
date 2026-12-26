using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The AI at its towns' marketplace (ADR-189): only the last step to the building it is saving for.</summary>
public class AdventureAiMarketTests
{
    /// <summary>A Haven town at (0, 0) with its entrance at (3, 6); hero A stands on it.</summary>
    private static readonly string[] Rows =
    [
        "............",
        "............",
        "............",
        "............",
        "............",
        "............",
        "...A........",
        "............",
        "............",
        "...........B",
    ];

    // With every dwelling standing, the Resource Silo (marketplace level 2) is next in the build order: 5000 gold and 5 ore (ADR-764). With
    // one marketplace a unit of lumber or ore costs 2500 gold and sells for 25.
    private const int SiloGold = 5000;

    [Fact]
    public void TheAi_BuysTheOreTheSiloLacks_WhenTheGoldCoversItWithinHalfTheTreasury()
    {
        var (state, town, traded) = Play(new ResourceSet(Gold: 60_000), marketplace: true);

        Assert.Equal(2, town.Level(BuiltInBuildings.Marketplace));
        Assert.Equal(
            [(ResourceType.Ore, TradeDirection.Buy, 5, 12_500)],
            traded.Select(t => (t.Resource, t.Direction, t.Amount, t.Gold)));
        Assert.True(state.GetPlayer(Blue).Resources.Gold <= 60_000 - 12_500 - SiloGold);
    }

    [Theory] // with the Silo and the Blacksmith the Mage Guild is next: 2000 gold, 5 lumber and 5 ore, so 25 000 gold for the ten units
    [InlineData(60_000, true)]
    [InlineData(40_000, false)] // more than half the treasury: neither, not the first alone
    public void TheAi_BuysBothResourcesTheMageGuildLacks_OrNone(int gold, bool buys)
    {
        var (_, town, traded) = Play(new ResourceSet(Gold: gold), marketplace: true, built =>
        {
            built.SetLevel(BuiltInBuildings.Marketplace, 2);
            built.SetLevel(BuiltInBuildings.Blacksmith, 1);
        });

        (ResourceType, TradeDirection, int, int)[] both = [(ResourceType.Lumber, TradeDirection.Buy, 5, 12_500), (ResourceType.Ore, TradeDirection.Buy, 5, 12_500)];
        Assert.Equal(buys ? both : [], traded.Select(t => (t.Resource, t.Direction, t.Amount, t.Gold)));
        Assert.Equal(buys ? 1 : 0, town.Level(BuiltInBuildings.MageGuild));
    }

    [Fact]
    public void TheAi_DoesNotTrade_WithoutAMarketplace()
    {
        var (_, town, traded) = Play(new ResourceSet(Gold: 60_000), marketplace: false);

        Assert.Empty(traded);
        Assert.Equal(0, town.Level(BuiltInBuildings.Marketplace)); // it lacks the lumber for the marketplace itself
    }

    [Fact]
    public void TheAi_DoesNotBuy_WhenTheTradeWouldTakeMoreThanHalfItsGold()
    {
        var (_, town, traded) = Play(new ResourceSet(Gold: 20_000), marketplace: true);

        Assert.Empty(traded);
        Assert.Equal(1, town.Level(BuiltInBuildings.Marketplace));
    }

    [Fact]
    public void TheAi_SellsSpareLumber_WhenOnlyGoldIsMissing_AndKeepsAStock()
    {
        // 500 gold short: 20 units of lumber, from the 80 beyond the 20 kept (the ore has none spare).
        var (state, town, traded) = Play(new ResourceSet(Gold: SiloGold - 500, Lumber: 100, Ore: 10), marketplace: true);

        Assert.Equal(2, town.Level(BuiltInBuildings.Marketplace));
        Assert.Equal([(ResourceType.Lumber, TradeDirection.Sell, 20, 500)], traded.Select(t => (t.Resource, t.Direction, t.Amount, t.Gold)));
        Assert.Equal(100 - 20, state.GetPlayer(Blue).Resources.Lumber);
    }

    [Fact]
    public void TheAi_DoesNotSell_WhenItsSpareStockFallsShortOfTheGold()
    {
        // 1000 gold short, but only 10 lumber are spare beyond the stock it keeps (250 gold).
        var (_, town, traded) = Play(new ResourceSet(Gold: SiloGold - 1000, Lumber: 30, Ore: 10), marketplace: true);

        Assert.Empty(traded);
        Assert.Equal(1, town.Level(BuiltInBuildings.Marketplace));
    }

    /// <summary>
    /// Blue's town with a fort, a tavern, every dwelling (a marketplace, and what <paramref name="build"/> adds), <paramref name="resources"/> on
    /// hand: one AI turn.
    /// </summary>
    private static (GameState State, Town Town, List<ResourcesTraded> Traded) Play(ResourceSet resources, bool marketplace, Action<Town>? build = null)
    {
        var state = Create(Rows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 1);
        town.SetLevel(BuiltInBuildings.Fort, 1);
        foreach (var line in state.Creatures.BaseCreaturesOf(TownIds.Haven))
        {
            town.SetDwelling(line.Id, 1);
        }

        town.SetLevel(BuiltInBuildings.Marketplace, marketplace ? 1 : 0);
        build?.Invoke(town);
        var session = Start(state);
        state.GetPlayer(Blue).Resources = resources;
        var traded = new List<ResourcesTraded>();
        session.Events.Subscribe<ResourcesTraded>(traded.Add);

        new AdventureAi(session, controlHumanSlots: true).PlayTurn();

        return (state, town, traded);
    }
}
