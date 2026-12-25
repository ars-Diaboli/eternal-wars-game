using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// Why a map object's service refuses (ADR-453): <see cref="ObjectShopRules"/> says it for the panel, and each command refuses with the same words.
/// </summary>
public class ObjectShopRulesTests
{
    private static readonly ResourceSet Plenty = new(Gold: 50_000, Lumber: 50, Ore: 50, Crystal: 50, Mercury: 50, Sulfur: 50);

    // The object's entrance is (3, 1) when placed at (2, 0); hero A starts just below it and steps onto it.
    private static (GameSession Session, T Object, Hero Hero) World<T>(string definition, int y = 0)
        where T : MapObject
    {
        var state = Create(".......", ".......", "...A...", ".......", "......B");
        var mapObject = Add<T>(state, definition, 2, y);
        if (mapObject is MapGarrison garrison)
        {
            garrison.Owner = Blue;
        }

        var session = Start(state);
        state.GetPlayer(Blue).Resources = Plenty;
        session.Step(A, Direction.North);
        return (session, mapObject, state.GetHero(A));
    }

    private static void Broke(GameSession session) => session.State.GetPlayer(Blue).Resources = new ResourceSet();

    [Fact]
    public void TheHillFort_UpgradesAStackOfTiersOneToThree_ThatThePlayerPaysFor()
    {
        var (session, fort, hero) = World<HillFort>(BuiltInMapObjects.HillFort);
        var state = session.State;
        hero.Army.Set(0, new CreatureStack("haven.footman", 10));
        hero.Army.Set(1, new CreatureStack("haven.lancer", 2));

        Assert.Null(ObjectShopRules.CheckUpgrade(state, hero, 0));
        Assert.Equal("Only stacks of tiers 1–3 that have an upgrade are upgraded here.", ObjectShopRules.CheckUpgrade(state, hero, 1)?.Text);
        Assert.Equal("The slot is empty.", ObjectShopRules.CheckUpgrade(state, hero, 2)?.Text);
        Assert.Equal("The slot is empty.", ObjectShopRules.CheckUpgrade(state, hero, 9)?.Text);
        Assert.Equal(ObjectShopRules.CheckUpgrade(state, hero, 1)?.Text, session.Execute(new UpgradeAtHillFortCommand(Blue, fort.Id, 1)).Error);
        Broke(session);
        Assert.Equal("Not enough resources.", ObjectShopRules.CheckUpgrade(state, hero, 0)?.Text);
        Assert.Equal("Not enough resources.", session.Execute(new UpgradeAtHillFortCommand(Blue, fort.Id, 0)).Error);
    }

    [Fact]
    public void TheFactory_SellsAMachineTheHeroLacks_ForGold()
    {
        var (session, factory, hero) = World<WarMachineFactory>(BuiltInMapObjects.WarMachineFactory);
        var state = session.State;

        Assert.Null(ObjectShopRules.CheckBuyMachine(state, hero, WarMachineSlot.Cart));
        Assert.Equal("Alpha already has that machine.", ObjectShopRules.CheckBuyMachine(state, hero, WarMachineSlot.Offensive)?.Text);
        Assert.Equal("Alpha already has that machine.", session.Execute(new BuyWarMachineAtFactoryCommand(Blue, factory.Id, WarMachineSlot.Offensive)).Error);
        Broke(session);
        Assert.Equal("Not enough gold.", ObjectShopRules.CheckBuyMachine(state, hero, WarMachineSlot.Cart)?.Text);
        Assert.Equal("Not enough gold.", session.Execute(new BuyWarMachineAtFactoryCommand(Blue, factory.Id, WarMachineSlot.Cart)).Error);
    }

    [Fact]
    public void TheMerchant_SellsWhatIsInStock_IntoABackpackWithRoom_ForGold()
    {
        var (session, merchant, hero) = World<ArtifactMerchant>(BuiltInMapObjects.ArtifactMerchant);
        var state = session.State;

        Assert.Null(ObjectShopRules.CheckBuyArtifact(state, hero, merchant, 0));
        Assert.Equal("Nothing is for sale in that slot.", ObjectShopRules.CheckBuyArtifact(state, hero, merchant, merchant.Stock.Count)?.Text);
        merchant.Sell(1);
        Assert.Equal("Nothing is for sale in that slot.", ObjectShopRules.CheckBuyArtifact(state, hero, merchant, 1)?.Text);
        Broke(session);
        Assert.Equal("Not enough gold.", ObjectShopRules.CheckBuyArtifact(state, hero, merchant, 0)?.Text);
        Assert.Equal("Not enough gold.", session.Execute(new BuyArtifactCommand(Blue, merchant.Id, 0)).Error);
        var artifact = merchant.Stock[0]!.Value;
        while (hero.Artifacts.AddToBackpack(artifact))
        {
        }

        Assert.Equal("Alpha's backpack is full.", ObjectShopRules.CheckBuyArtifact(state, hero, merchant, 0)?.Text);
        Assert.Equal("Alpha's backpack is full.", session.Execute(new BuyArtifactCommand(Blue, merchant.Id, 0)).Error);
    }

    [Fact]
    public void TheRefugeeCamp_SellsUpToTheCreaturesWaiting_IntoAnArmyWithRoom()
    {
        var (session, camp, hero) = World<RefugeeCamp>(BuiltInMapObjects.RefugeeCamp);
        var state = session.State;
        var creature = state.Creatures.Get(camp.Creature!.Value);

        Assert.Null(ObjectShopRules.CheckRecruitRefugees(state, hero, camp, 1));
        Assert.Equal($"Only {camp.Available} creatures wait here.", ObjectShopRules.CheckRecruitRefugees(state, hero, camp, 0)?.Text);
        Assert.Equal($"Only {camp.Available} creatures wait here.", ObjectShopRules.CheckRecruitRefugees(state, hero, camp, camp.Available + 1)?.Text);
        Broke(session);
        Assert.Equal("Not enough resources.", ObjectShopRules.CheckRecruitRefugees(state, hero, camp, 1)?.Text);
        session.State.GetPlayer(Blue).Resources = Plenty;
        string[] others = ["haven.pikeman", "haven.zealot", "haven.archer", "haven.crusader", "haven.guardian", "haven.inquisitor"]; // tiers 1–2: never a refugee
        for (var slot = 1; slot < Army.SlotCount; slot++)
        {
            hero.Army.Set(slot, new CreatureStack(others[slot - 1], 1));
        }

        Assert.Equal($"Alpha has no free slot for {creature.Name}.", ObjectShopRules.CheckRecruitRefugees(state, hero, camp, 1)?.Text);
        Assert.Equal($"Alpha has no free slot for {creature.Name}.", session.Execute(new RecruitAtRefugeeCampCommand(Blue, camp.Id, 1)).Error);
    }

    [Fact]
    public void TheMapTavern_HiresAnOfferOfTheWeek_WithinTheHeroLimit_ForTheHeroCost()
    {
        var (session, tavern, hero) = World<MapTavern>(BuiltInMapObjects.MapTavern);
        var state = session.State;
        var offer = MapTavernRules.Offers(state, tavern)[0].Id;

        Assert.Null(ObjectShopRules.CheckHire(state, hero, tavern, offer));
        Assert.Equal("nobody is not offered here this week.", ObjectShopRules.CheckHire(state, hero, tavern, "nobody")?.Text);
        Broke(session);
        Assert.Equal("A hero costs 2500 gold.", ObjectShopRules.CheckHire(state, hero, tavern, offer)?.Text);
        Assert.Equal("A hero costs 2500 gold.", session.Execute(new HireAtMapTavernCommand(Blue, tavern.Id, offer)).Error);
        state.GetPlayer(Blue).MaxHeroes = 1;
        Assert.Equal(TavernRules.LimitRefusal(state, Blue), ObjectShopRules.CheckHire(state, hero, tavern, offer));
    }

    [Fact]
    public void TheGarrison_LetsItsOwnersHeroMoveWholeStacks_KeepingOne()
    {
        var (session, garrison, hero) = World<MapGarrison>(BuiltInMapObjects.Garrison, y: 1); // the garrison's middle cell is (3, 1)
        Assert.Equal(new MapPosition(3, 1), hero.Position);

        Assert.Null(ObjectShopRules.CheckGarrisonOwner(garrison, Blue));
        Assert.Equal("Only the garrison's owner moves troops in or out.", ObjectShopRules.CheckGarrisonOwner(garrison, Red)?.Text);
        Assert.Equal("Alpha must keep at least one stack.", ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, 0, toGarrison: true)?.Text);
        Assert.Equal("Alpha must keep at least one stack.", session.Execute(new MoveGarrisonStackCommand(Blue, garrison.Id, 0, ToGarrison: true)).Error);
        Assert.Equal("The slot is empty.", ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, 0, toGarrison: false)?.Text);
        hero.Army.Set(1, new CreatureStack("haven.archer", 3));
        Assert.Null(ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, 1, toGarrison: true));
        string[] others = ["haven.pikeman", "haven.zealot", "haven.monk", "haven.griffin", "haven.lancer", "haven.paladin", "haven.priest"];
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            garrison.Troops.Set(slot, new CreatureStack(others[slot], 1));
        }

        Assert.Equal("There is no free slot for that stack.", ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, 1, toGarrison: true)?.Text);
        Assert.Equal("There is no free slot for that stack.", session.Execute(new MoveGarrisonStackCommand(Blue, garrison.Id, 1, ToGarrison: true)).Error);
        garrison.Owner = Red;
        Assert.Equal("Only the garrison's owner moves troops in or out.", ObjectShopRules.CheckMoveGarrisonStack(hero, garrison, 1, toGarrison: true)?.Text);
    }

    [Fact]
    public void TheSchool_TeachesALessonOfTheHeros_NotLearned_WithRoom_ForItsPrice()
    {
        var (session, school, hero) = World<SkillSchool>(BuiltInMapObjects.WarAcademy);
        var state = session.State;
        var lessons = SkillSchoolRules.LessonsOf(school, A);
        var open = lessons.First(l => SkillSchoolRules.StateOf(hero, l) == LessonState.Open);

        Assert.Null(ObjectShopRules.CheckLesson(state, hero, school, open.Skill));
        Assert.Equal("The war academy does not offer Alpha that skill.", ObjectShopRules.CheckLesson(state, hero, school, "nothing")?.Text);
        Broke(session);
        Assert.Equal("Not enough resources.", ObjectShopRules.CheckLesson(state, hero, school, open.Skill)?.Text);
        Assert.Equal("Not enough resources.", session.Execute(new TakeLessonCommand(Blue, school.Id, open.Skill)).Error);
        hero.Skills.Set(open.Skill, open.Level);
        var learned = $"Alpha knows {BuiltInSkills.Get(open.Skill).Name} at that level already.";
        Assert.Equal(learned, ObjectShopRules.CheckLesson(state, hero, school, open.Skill)?.Text);
        Assert.Equal(learned, session.Execute(new TakeLessonCommand(Blue, school.Id, open.Skill)).Error);
    }
}
