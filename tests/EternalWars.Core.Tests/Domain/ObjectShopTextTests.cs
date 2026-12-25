using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The words of a map object's service panel (ADR-453): what each object offers and its rows, the rule values from the rules.</summary>
public class ObjectShopTextTests
{
    [Fact]
    public void EachObject_SaysWhatItOffers()
    {
        Assert.Equal("Upgrades stacks of tiers 1–3 for 150 % of the upgrade price.", ObjectShopText.HillFort);
        Assert.Equal("War machines at the blacksmith's prices.", ObjectShopText.Factory);
        Assert.Equal("Artifacts for twice their worth; new stock on the first day of every month.", ObjectShopText.Merchant);
        Assert.Equal("(sold)", ObjectShopText.Sold);
        Assert.Equal("No refugees this week.", ObjectShopText.NoRefugees);
        Assert.Equal("Heroes of any faction, the same for every player; a new pool every week.", ObjectShopText.Tavern);
        Assert.Equal("In the garrison:", ObjectShopText.GarrisonTroops);
        Assert.Equal((" each", " a lesson"), (ObjectShopText.Each, ObjectShopText.ALesson));
    }

    [Fact]
    public void TheRows_NameTheStacksArtifactsAndHeroes()
    {
        var state = Create("...........", "...........", "A..........");
        var camp = Add<RefugeeCamp>(state, BuiltInMapObjects.RefugeeCamp, 0, 0);
        var school = Add<SkillSchool>(state, BuiltInMapObjects.University, 4, 0);
        Start(state);
        var hero = state.GetHero(A);
        var footman = state.Creatures.Get("haven.footman");
        var crusader = state.Creatures.Get("haven.crusader");
        var stack = new CreatureStack(footman.Id, 10);
        var artifact = state.Artifacts.All.First();

        Assert.Equal("Refugee camp: Alpha", ObjectShopText.Title(camp, hero));
        Assert.Equal("10 × Footman → Crusader", ObjectShopText.Upgrade(stack, footman, crusader));
        Assert.Equal("10 × Footman: cannot be upgraded here", ObjectShopText.NoUpgrade(stack, footman));
        Assert.Equal(("Buy Cart", "Cart (owned)"), (ObjectShopText.Machine("Cart", owned: false), ObjectShopText.Machine("Cart", owned: true)));
        Assert.Equal($"{artifact.Name} ({artifact.Tier})", ObjectShopText.Artifact(artifact));
        camp.Available = 6;
        Assert.Equal("6 Footman wait here,", ObjectShopText.Refugees(camp, footman));
        Assert.Equal("Hire 4", ObjectShopText.Hire(4));
        Assert.Equal("Alpha has nothing the altar accepts.", ObjectShopText.NothingToSacrifice(hero));
        Assert.Equal($"Sacrifice 10 × Footman: {10 * footman.Health * 2} experience", ObjectShopText.Sacrifice(stack, footman));
        Assert.Equal($"Sacrifice {artifact.Name}: {ArtifactMerchantRules.Value(artifact.Tier)} experience", ObjectShopText.Sacrifice(artifact));
        Assert.Equal("Rumour has it: the roads are long.", ObjectShopText.Rumour("the roads are long."));
        var offer = state.HeroRoster.Standard.First();
        Assert.Equal($"Hire {offer.Name} ({BuiltInMapObjects.TownName(offer.Town)}, {offer.Class.DisplayName()})", ObjectShopText.Offer(offer)); // the town's name, not its id
        Assert.Equal("Alpha's army (a hero keeps one stack):", ObjectShopText.GarrisonArmy(hero));
        Assert.Equal(("Leave 10 × Footman", "Take 10 × Footman"), (ObjectShopText.MoveStack(stack, footman, true), ObjectShopText.MoveStack(stack, footman, false)));
        Assert.Equal("Nothing to teach Alpha.", ObjectShopText.NothingToTeach(hero));
        Assert.Equal("The magic schools:", ObjectShopText.Lessons(school));
    }

    [Fact]
    public void ALesson_SaysTheSkillAndLevel_AndWhetherItIsLearnedOrHasNoRoom()
    {
        var hero = Create("A....").GetHero(A);
        hero.Skills.ReplaceWith(new Dictionary<SkillId, SkillLevel> { [BuiltInSkills.Melee] = SkillLevel.Basic });
        var melee = BuiltInSkills.Get(BuiltInSkills.Melee);
        var logistics = BuiltInSkills.Get(BuiltInSkills.Logistics);
        var group = BuiltInSkills.GroupOf(logistics.Id).Name;

        Assert.Equal($"{melee.Name} to Advanced", ObjectShopText.Lesson(hero, new Lesson(melee.Id, SkillLevel.Advanced, NewGroup: false)));
        Assert.Equal($"{melee.Name} to Basic (learned)", ObjectShopText.Lesson(hero, new Lesson(melee.Id, SkillLevel.Basic, NewGroup: false)));
        Assert.Equal($"New group {group}: {logistics.Name} (Basic)", ObjectShopText.Lesson(hero, new Lesson(logistics.Id, SkillLevel.Basic, NewGroup: true)));
        var others = BuiltInSkills.Groups.Where(g => !g.IsFaction && g.Id != BuiltInSkills.GroupOf(melee.Id).Id && g.Id != BuiltInSkills.GroupOf(logistics.Id).Id)
            .Take(HeroSkills.MaxGroups - 1);
        foreach (var other in others)
        {
            hero.Skills.Set(BuiltInSkills.SkillsOf(other.Id).First().Id, SkillLevel.Basic);
        }

        Assert.Equal(
            $"New group {group}: {logistics.Name} (Basic) (no room for another group)",
            ObjectShopText.Lesson(hero, new Lesson(logistics.Id, SkillLevel.Basic, NewGroup: true)));
    }

    [Fact]
    public void TheStatus_IsEmptyForADoneCommand_AndTheRefusalOtherwise()
    {
        Assert.Equal("", ObjectShopText.Status(CommandResult.Accepted()));
        Assert.Equal("Refused: Not enough gold.", ObjectShopText.Status(CommandResult.Rejected(KeyedLine.Written("Not enough gold."))));
    }
}
