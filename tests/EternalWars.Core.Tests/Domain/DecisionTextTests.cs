using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The words of the question card (ADR-309, ADR-453): each question's prompt and answers, as the card shows them.</summary>
public class DecisionTextTests
{
    private static readonly HeroId Hero = A;
    private static readonly MapObjectId Thing = new(1);

    [Fact]
    public void TheAnswers_HaveTheirWords()
    {
        Assert.Equal(
            ["OK", "Next", "Leave", "Stay", "Gold", "Experience", "Buy", "Pay", "Open", "Accept", "Let them go", "Fight", "Keep", "Quick combat"],
            [
                DecisionText.Ok, DecisionText.Next, DecisionText.Leave, DecisionText.Stay, DecisionText.Gold, DecisionText.Experience, DecisionText.Buy,
                DecisionText.Pay, DecisionText.Open, DecisionText.Accept, DecisionText.LetThemGo, DecisionText.Fight, DecisionText.Keep,
                DecisionText.QuickCombat,
            ]);
    }

    [Fact]
    public void TheMapSitesQuestions_SayWhatIsOffered()
    {
        var state = Create("...........", "...........", "...........", "A..........");
        var deposit = Add<Deposit>(state, DepositRules.Id(ResourceType.Crystal), 0, 0);
        var arena = Add<TrainingSite>(state, BuiltInMapObjects.Arena, 4, 0);
        var box = Add<PandorasBox>(state, BuiltInMapObjects.PandorasBox, 8, 0);
        Start(state);

        Assert.Equal("Which treasure do you want?", DecisionText.Chest);
        Assert.Equal("Buy the map of the surface?", DecisionText.Cartographer(new CartographerDecision(Hero, Thing, 0, 1000)));
        Assert.Equal("Buy the map of the underground?", DecisionText.Cartographer(new CartographerDecision(Hero, Thing, 1, 1000)));
        Assert.Equal("Spend 1000 gold to reveal the surface", DecisionText.MapOffer(new CartographerDecision(Hero, Thing, 0, 1000)));
        Assert.Equal("Open the crystal vein as a mine?", DecisionText.Deposit(state, new DepositDecision(Hero, deposit.Id, default)));
        Assert.Equal("The sphinx asks: What runs?", DecisionText.Sphinx(new SphinxDecision(Hero, Thing, "What runs?", ["a", "b"], 0)));
        Assert.Equal(
            "A Pandora's box. Nobody knows what waits inside, or what guards it. Open it?", DecisionText.PandorasBox(state, new PandorasBoxDecision(Hero, box.Id)));
        Assert.Equal(
            "Which skill should Alpha learn?", DecisionText.WitchHut(state, new WitchHutDecision(Hero, Thing, [])));
        Assert.Equal("How should Alpha train at the Arena?", DecisionText.Training(state, new TrainingDecision(Hero, arena.Id, [TrainingOption.Attack], false)));
        Assert.Equal("+2 Attack", DecisionText.TrainingStat(PrimaryStat.Attack));
        Assert.Equal("+2 Spell Power", DecisionText.TrainingStat(PrimaryStat.SpellPower));
        Assert.Equal("Town gate: go to which town?", DecisionText.TownGate);
        Assert.Equal("Castlebridge", DecisionText.TownGateTown(new TownGateOption(Thing, "Castlebridge", true)));
        Assert.Equal("Castlebridge (entrance blocked)", DecisionText.TownGateTown(new TownGateOption(Thing, "Castlebridge", false)));
    }

    [Fact]
    public void ASkillOffered_ShowsTheLevelTheHeroWouldReach()
    {
        var state = Create("A....");
        Start(state);
        var hero = state.GetHero(A);
        hero.Skills.ReplaceWith(new Dictionary<SkillId, SkillLevel> { [BuiltInSkills.Melee] = SkillLevel.Basic });
        var melee = BuiltInSkills.Get(BuiltInSkills.Melee).Name;
        var armor = BuiltInSkills.Get(BuiltInSkills.Armor).Name;

        Assert.Equal($"{melee} (Advanced)", DecisionText.WitchHutSkill(hero, BuiltInSkills.Melee));
        Assert.Equal($"{armor} (Basic)", DecisionText.WitchHutSkill(hero, BuiltInSkills.Armor));
        Assert.Equal($"{melee} → Advanced", DecisionText.LevelUpSkill(hero, BuiltInSkills.Melee));
        Assert.Equal(
            "Alpha reached level 5: +1 Spell Power. Choose a skill:",
            DecisionText.LevelUp(state, new LevelUpDecision(Hero, 5, [BuiltInSkills.Melee], PrimaryStat.SpellPower)));
    }

    [Fact]
    public void AMapEvent_ShowsItsMessageAndRewards_ItsDialogueLineByLine_AndAFullArmysStacks()
    {
        var state = Create("A....");
        Start(state);

        Assert.Equal("Hello.", DecisionText.MapEvent(new MapEventDecision(Hero, "e", "Hello.", [], [])));
        Assert.Equal("A gift.\n\n+500 gold\n+1 Attack", DecisionText.MapEvent(new MapEventDecision(Hero, "e", "A gift.", [KeyedLine.Written("+500 gold"), KeyedLine.Written("+1 Attack")], [])));
        var dialogue = new MapEventDecision(Hero, "e", "", [], []) { Dialogue = [new DialogueLine("Scout", "Riders."), new DialogueLine("", "They wait.")] };
        Assert.Equal("Scout:\nRiders.\n\n(1 / 2)", DecisionText.DialogueLine(dialogue, 0));
        Assert.Equal("They wait.\n\n(2 / 2)", DecisionText.DialogueLine(dialogue, 1));
        var single = new MapEventDecision(Hero, "e", "", [], []) { Dialogue = [new DialogueLine("Scout", "Riders.")] };
        Assert.Equal("Scout:\nRiders.", DecisionText.DialogueLine(single, 0));
        Assert.Equal(
            "Alpha's army is full. Keep which stacks (up to 7)?",
            DecisionText.ArmyChoice(state, new MapEventArmyDecision(Hero, [new CreatureStack("haven.footman", 1)])));
        Assert.Equal("4 × Paladin", DecisionText.Stack(state, new CreatureStack("haven.paladin", 4)));
        Assert.Equal("4 × nobody.known", DecisionText.Stack(state, new CreatureStack("nobody.known", 4)));
    }

    [Fact]
    public void Guards_OfferToJoin_OrTryToFlee()
    {
        var state = Create("A....");
        Start(state);
        var join = new GuardEncounterDecision(Hero, Thing, GuardOffer.Join, new CreatureId("haven.pikeman"), 5);
        var flee = join with { Offer = GuardOffer.Flee };

        Assert.Equal("5 × Pikeman offer to join you.", DecisionText.Guard(state, join));
        Assert.Equal("5 × Pikeman try to flee.", DecisionText.Guard(state, flee));
        Assert.Equal("Accept", DecisionText.GuardAccept(join));
        Assert.Equal("Let them go", DecisionText.GuardAccept(flee));
    }

    [Fact]
    public void ABattle_SaysItsRound_TheWidthChoice_OrWhoFightsElsewhere()
    {
        var state = Create("A....");
        Start(state);

        Assert.Equal("Your Tactics lets you choose the battlefield width:", DecisionText.BattleWidth);
        Assert.Equal("Blue fights a battle on another computer.", DecisionText.BattleElsewhere(state, [Blue]));
        Assert.Equal("Blue and Red fight a battle on another computer.", DecisionText.BattleElsewhere(state, [Blue, Red]));
        var battle = TestBattle.Create().State;
        battle.Round = 3;
        Assert.Equal("Battle, round 3.", DecisionText.BattleRound(battle));
    }
}
