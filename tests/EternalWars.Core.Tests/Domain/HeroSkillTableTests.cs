using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The hero screen's secondary skills (ADR-463): each group the hero has as a whole row of its three skills.</summary>
public class HeroSkillTableTests
{
    [Fact]
    public void AHeroWithoutSkills_HasAnEmptyTable()
    {
        var hero = Create("A").GetHero(A);
        foreach (var skill in hero.Skills.Levels.Keys.ToList())
        {
            hero.Skills.Set(skill, SkillLevel.None);
        }

        Assert.Empty(HeroSkillTable.Of(hero));
    }

    [Fact]
    public void EachGroupTheHeroHas_IsAWholeRowOfItsThreeSkills_InTheCataloguesOrder_TheUnlearnedOnesUnknown()
    {
        var hero = Create("A").GetHero(A);
        foreach (var skill in hero.Skills.Levels.Keys.ToList())
        {
            hero.Skills.Set(skill, SkillLevel.None);
        }

        hero.Skills.Set(BuiltInSkills.Logistics, SkillLevel.Advanced);
        hero.Skills.Set(BuiltInSkills.Melee, SkillLevel.Basic);
        hero.Skills.Set(BuiltInSkills.Archery, SkillLevel.Expert);

        var table = HeroSkillTable.Of(hero);

        Assert.Equal(["offense", "pathfinding"], table.Select(r => r.Group.Id)); // the catalogue's order, not the order learned
        var offense = table[0];
        Assert.Equal(4, offense.Points);
        Assert.Equal([BuiltInSkills.Melee, BuiltInSkills.Archery, BuiltInSkills.Marksmanship], offense.Skills.Select(c => c.Skill.Id));
        Assert.Equal([true, true, false], offense.Skills.Select(c => c.Known));
        var pathfinding = table[1];
        Assert.Equal(2, pathfinding.Points);
        Assert.Equal([false, true, false], pathfinding.Skills.Select(c => c.Known));
        Assert.Equal(SkillLevel.Advanced, pathfinding.Skills[1].Learned);
    }

    [Fact]
    public void ACellShowsTheLearnedLevel_AndTheLevelItsArtifactsRaiseItTo()
    {
        var state = Create("A");
        var hero = state.GetHero(A);
        hero.Skills.Set(BuiltInSkills.Armor, SkillLevel.Expert);
        hero.Artifacts.ReplaceWith([new ArtifactId("gilded-hourglass")], [], state.Artifacts); // every learned skill +1

        var armor = HeroSkillTable.Of(hero).Single(r => r.Group.Id == "defense").Skills[0];

        Assert.Equal((SkillLevel.Expert, SkillLevel.Master), (armor.Learned, armor.Level));
    }
}
