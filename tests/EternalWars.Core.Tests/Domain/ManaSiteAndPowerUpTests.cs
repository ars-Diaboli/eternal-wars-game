using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The second catalogue's buffs, mana sites, power-ups and the Mage's Chest (ADR-069, ADR-070).</summary>
public class ManaSiteAndPowerUpTests
{
    // The entrance is north of hero A.
    private static (GameSession Session, T Site) World<T>(string definition)
        where T : MapObject
    {
        var state = Create(".........", ".........", "...A.....", ".........", "C.......B");
        var site = AddAtEntrance<T>(state, definition, 3, 1);
        return (Start(state), site);
    }

    [Theory]
    [InlineData(BuiltInMapObjects.CloverField, 1, 0, 0)]
    [InlineData(BuiltInMapObjects.Rainbow, 2, 0, 0)]
    [InlineData(BuiltInMapObjects.RallyFlag, 1, 1, BuffRules.RallyFlagMovement)]
    public void TheNewBuffs_GiveLuckMoraleAndMovement_ForTheNextBattle(string definition, int luck, int morale, int movement)
    {
        var (session, site) = World<BuffSite>(definition);
        var hero = session.State.GetHero(A);
        var gained = new List<HeroMovementGained>();
        session.Events.Subscribe<HeroMovementGained>(e => { if (e.Amount > 0) gained.Add(e); });

        session.Visit(A, site);
        session.Visit(A, site); // once a day

        Assert.Equal((luck, morale, movement), (hero.TotalLuck, hero.TotalMorale, gained.Sum(g => g.Amount)));
        Assert.All(hero.Statuses, s => Assert.Equal(StatusExpiry.NextBattle, s.Expires));
    }

    [Fact]
    public void TheManaVortex_DoublesTheMaximum_UntilSpent_OnceAWeekPerHero()
    {
        var (session, vortex) = World<BuffSite>(BuiltInMapObjects.ManaVortex);
        var hero = session.State.GetHero(A);
        hero.Knowledge = 3;
        var max = hero.MaxMana;
        Assert.True(max > 0);

        session.Visit(A, vortex);
        Assert.Equal(2 * max, hero.Mana);

        hero.Mana -= max / 2;
        session.PlayUntilDay(3);
        var mana = hero.Mana;
        session.Visit(A, vortex); // the same week: nothing
        Assert.Equal(mana, hero.Mana);
        session.PlayUntilDay(8);
        session.Visit(A, vortex);
        Assert.Equal(2 * max, hero.Mana);
    }

    [Fact]
    public void TheFountainOfMagic_GivesHalfTheMaximumBack_UpToIt()
    {
        var (session, fountain) = World<BuffSite>(BuiltInMapObjects.FountainOfMagic);
        var hero = session.State.GetHero(A);
        hero.Knowledge = 4;
        var max = hero.MaxMana;
        hero.Mana = 0;

        session.Visit(A, fountain);
        Assert.Equal(max / 2, hero.Mana);
        session.NextDay();
        var mana = hero.Mana; // with the day's own recovery
        session.Visit(A, fountain); // weekly per hero
        Assert.Equal(mana, hero.Mana);
        session.PlayUntilDay(8);
        hero.Mana = (max / 2) + 1;
        session.Visit(A, fountain);
        Assert.Equal(max, hero.Mana); // not above the maximum

        Assert.Equal(2 * max, BuffRules.ManaAfter(BuffRule.FountainOfMagic, 2 * max, max)); // never lowers a vortex's mana
    }

    [Theory]
    [InlineData(BuiltInMapObjects.TrainingGrounds, PrimaryStat.Attack)]
    [InlineData(BuiltInMapObjects.MarlettoTower, PrimaryStat.Defense)]
    [InlineData(BuiltInMapObjects.StarAxis, PrimaryStat.SpellPower)]
    [InlineData(BuiltInMapObjects.GardenOfRevelation, PrimaryStat.Knowledge)]
    public void TheOneStatSites_RaiseTheirStatByOne_OncePerHero(string definition, PrimaryStat stat)
    {
        var (session, site) = World<TrainingSite>(definition);
        var hero = session.State.GetHero(A);
        var before = hero.Stat(stat);

        session.Step(A, Direction.North);
        session.NextDay();
        session.Visit(A, site);

        Assert.Null(session.State.PendingDecision);
        Assert.Equal(before + 1, hero.Stat(stat));
    }

    [Fact]
    public void ADreamTeacher_GivesFiveHundred_PlusFiveHundredForEveryOtherOneTheHeroLearntAt()
    {
        var (session, first) = World<TrainingSite>(BuiltInMapObjects.DreamTeacher);
        var second = Add<TrainingSite>(session.State, BuiltInMapObjects.DreamTeacher, 5, 0);
        var third = Add<TrainingSite>(session.State, BuiltInMapObjects.DreamTeacher, 5, 3);
        LookAgain(session.State);
        var hero = session.State.GetHero(A);

        session.Visit(A, first);
        Assert.Equal(500, hero.Experience);
        session.Visit(A, second);
        Assert.Equal(500 + 1000, hero.Experience);
        session.TakeLevelUps();
        session.Visit(A, second); // once per hero
        session.Visit(A, third);
        Assert.Equal(500 + 1000 + 1500, hero.Experience);

        session.TakeLevelUps();
        session.Step(A, Direction.East); // making way for Charlie
        session.Visit(C, third); // another hero starts at 500
        Assert.Equal(500, session.State.GetHero(C).Experience);
    }

    [Fact]
    public void TheMagesChest_FollowsItsOdds_AndVanishes()
    {
        var rolls = Enumerable.Range(1, 2000).Select(seed => LootRules.Roll(LootRule.MagesChest, new GameRandom((ulong)seed))).ToList();

        Assert.InRange(rolls.Count(r => r.Artifact is null), 50, 160); // 5 %
        Assert.InRange(rolls.Count(r => r.Artifact == ArtifactTier.Major), 50, 160); // 5 %
        Assert.InRange(rolls.Count(r => r.Artifact == ArtifactTier.Minor && r.Resources.IsEmpty), 1080, 1320); // 60 %
        var withGold = rolls.Where(r => r.Artifact == ArtifactTier.Minor && !r.Resources.IsEmpty).ToList();
        Assert.InRange(withGold.Count, 500, 700); // 30 %
        Assert.All(withGold, r => Assert.Equal(r.Resources, new ResourceSet(Gold: r.Resources.Gold)));
        Assert.All(withGold, r => Assert.True(r.Resources.Gold is >= 500 and <= 1000 && r.Resources.Gold % 100 == 0));
        Assert.Equal(1000, withGold.Max(r => r.Resources.Gold));

        var state = Create("...", ".A.");
        var chest = Add<LootSite>(state, BuiltInMapObjects.MagesChest, 1, 0);
        var session = Start(state);
        var found = new List<LootFound>();
        session.Events.Subscribe<LootFound>(found.Add);
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.Step(A, Direction.North));
        Assert.Equal(new MapPosition(1, 1), state.GetHero(A).Position);
        Assert.Single(found);
        Assert.Null(state.FindObject(chest.Id));
    }

    [Fact]
    public void PortalsAreCalledPortals_TheIdsStay()
    {
        Assert.Equal("Portal", MapObjectCatalog.Default.Get(BuiltInMapObjects.TwoWayMonolith).Name);
        Assert.Equal("One-way portal", MapObjectCatalog.Default.Get(BuiltInMapObjects.OneWayMonolithEntrance).Name);
        Assert.Equal("monolith.two-way", BuiltInMapObjects.TwoWayMonolith);
    }
}
