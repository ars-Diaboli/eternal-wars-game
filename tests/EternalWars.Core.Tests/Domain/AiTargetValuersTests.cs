using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The adventure AI's target valuers (<see cref="AiTargetValuers"/>): every map object kind is listed once, valued or passed over, and each
/// valuer reads the instance type of its kind (<see cref="MapObjectKinds"/>); a few valuers checked on their own.
/// </summary>
public sealed class AiTargetValuersTests
{
    [Fact]
    public void EveryKind_IsListedOnce_ValuedOrPassedOver()
    {
        var listed = AiTargetValuers.All.Select(e => e.Kind).ToList();

        Assert.Equal(Enum.GetValues<MapObjectKind>().Order(), listed.Order());
        Assert.Equal(listed.Count, listed.Distinct().Count());
    }

    [Fact]
    public void EachValuer_ValuesTheInstanceTypeOfItsKind()
    {
        Assert.All(AiTargetValuers.All.Where(e => e.Valuer is not null), e => Assert.Equal(MapObjectKinds.Get(e.Kind).Type, e.Valuer!.ObjectType));
        Assert.All(AiTargetValuers.All, e => Assert.Same(e.Valuer, AiTargetValuers.For(e.Kind)));
    }

    [Fact]
    public void AQuestGate_IsPassedOver_ASeersHutAndAQuestGuardAreValued()
    {
        Assert.Null(AiTargetValuers.For(MapObjectKind.QuestGate));
        Assert.NotNull(AiTargetValuers.For(MapObjectKind.SeerHut));
        Assert.Same(AiTargetValuers.For(MapObjectKind.SeerHut), AiTargetValuers.For(MapObjectKind.QuestGuard));
    }

    [Fact]
    public void APile_IsWorthItsGold_WithNobodyToBeat()
    {
        var state = Create("A.......B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Ore), 3, 0);
        pile.Amount = 7;
        Steady(state);
        var scan = Scans(state);

        var target = AiTargetValuers.For(MapObjectKind.ResourcePile)!.Value(scan(), pile, pile.VisitPosition);

        Assert.Equal(new AiTarget(pile.VisitPosition, AiContext.GoldValue(ResourceType.Ore, 7), MaxLoss: AiWeights.Default.MonsterLoss), target);
    }

    [Fact]
    public void AMine_IsWorthItsIncome_UntilItIsOurs()
    {
        var state = Create(".........", ".........", "...A.....", ".........", "........B");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 2, 0);
        Steady(state);
        var valuer = AiTargetValuers.For(MapObjectKind.Mine)!;
        var scan = Scans(state);

        var target = valuer.Value(scan(), mine, mine.VisitPosition);
        mine.Owner = Blue;
        var owned = valuer.Value(scan(), mine, mine.VisitPosition);

        Assert.Equal(new AiTarget(mine.VisitPosition, AiWeights.Default.MineDays * mine.DailyYield, Later: true), target);
        Assert.Null(owned);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnEnemyTown_WithAHeroAtItsGate_IsValuedByWhatTheAiSees(bool inSight)
    {
        // Red's hero B stands on its town's entrance (23, 6). Seen, it is fought first, with the town's worth; out of Blue's sight it is not
        // known, and the town is valued by its (empty) garrison.
        var state = Create(
            new GameOptions(FogMode.ShroudWithRefog),
            new string('.', 40), new string('.', 40), new string('.', 40), new string('.', 40), new string('.', 40), new string('.', 40),
            (inSight ? new string('.', 20) + "A.." : "A" + new string('.', 22)) + "B" + new string('.', 16));
        var town = AddTown(state, TownIds.Haven, 20, 0, Red);
        Steady(state);
        var scan = Scans(state);
        Assert.Equal(inSight, state.CanSee(Blue, state.GetHero(B)));

        var target = AiTargetValuers.For(MapObjectKind.Town)!.Value(scan(), town, town.VisitPosition);

        var weights = AiWeights.Default;
        var worth = weights.TownValue + weights.EnemyTownValue + (town.Dwellings.Count * weights.TownDwellingValue);
        Assert.NotNull(target);
        Assert.Equal(inSight, target.Value.Opponent is not null);
        if (inSight)
        {
            Assert.True(target.Value.Value > worth + weights.EnemyHeroValue);
        }
        else
        {
            Assert.Equal(new AiTarget(town.VisitPosition, worth, MaxLoss: weights.FightLoss, Siege: SiegeRules.SpecOf(town)), target);
        }
    }

    /// <summary>The game started, and a new target list for hero A each call.</summary>
    private static Func<TargetScan> Scans(GameState state)
    {
        var ai = new AiContext(Start(state), AiWeights.Default, controlHumanSlots: true);
        var values = new TargetValuer(ai, new ThreatMap(ai));
        return () => new TargetScan(values, ai, state.GetHero(A));
    }
}
