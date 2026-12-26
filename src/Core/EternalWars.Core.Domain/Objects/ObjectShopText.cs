using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The words of a map object's service panel (ADR-068, ADR-079, ADR-082, ADR-139, ADR-453): what the object offers, its rows and the status of
/// the last command. Why a row cannot be taken is <see cref="ObjectShopRules"/>'.
/// </summary>
public static class ObjectShopText
{
    /// <summary>A hill fort's offer, from its rule values.</summary>
    public static string HillFort => Texts.Line("shop.hill-fort", ("tier", HillFortRules.MaxTier), ("percent", HillFortRules.CostPercent));

    /// <summary>A War Machine Factory's offer.</summary>
    public static string Factory => Texts.Line("shop.factory");

    /// <summary>An artifact merchant's offer (MAP-33: twice the worth, a new stock each month).</summary>
    public static string Merchant => Texts.Line("shop.merchant");

    /// <summary>An artifact merchant's slot sold this month.</summary>
    public static string Sold => Texts.Line("shop.sold");

    /// <summary>A refugee camp without creatures.</summary>
    public static string NoRefugees => Texts.Line("shop.no-refugees");

    /// <summary>After a refugee camp's price: the price is of one creature.</summary>
    public static string Each => " " + Texts.Line("town.cost-each");

    /// <summary>A map tavern's offer (ADR-070, ADR-071).</summary>
    public static string Tavern => Texts.Line("shop.tavern");

    /// <summary>Above the garrison's own troops.</summary>
    public static string GarrisonTroops => Texts.Line("shop.garrison-troops");

    /// <summary>After a school's price: the price is of one lesson.</summary>
    public static string ALesson => " " + Texts.Line("shop.a-lesson");

    /// <summary>The panel's title: the object and the hero at it.</summary>
    public static string Title(MapObject mapObject, Hero hero) => Texts.Labelled(mapObject.Definition.Name, hero.Name);

    /// <summary>What the last command said: nothing when it was done, else its refusal.</summary>
    public static string Status(CommandResult result) => result.IsAccepted ? "" : Texts.Line("common.refused", ("reason", result.Error));

    /// <summary>A stack a hill fort upgrades, and what it becomes.</summary>
    public static string Upgrade(CreatureStack stack, CreatureDefinition creature, CreatureDefinition upgraded) =>
        $"{stack.Count} × {Texts.Shown(creature.Name)} → {Texts.Shown(upgraded.Name)}";

    /// <summary>A stack a hill fort does not upgrade.</summary>
    public static string NoUpgrade(CreatureStack stack, CreatureDefinition creature) =>
        Texts.Line("shop.no-upgrade", ("count", stack.Count), ("creature", creature.Name));

    /// <summary>A machine the factory sells, or the hero has already.</summary>
    public static string Machine(string name, bool owned) => Texts.Line(owned ? Texts.Key("shop.owned") : Texts.Key("shop.buy"), ("machine", name));

    /// <summary>An artifact the merchant sells.</summary>
    public static string Artifact(ArtifactDefinition artifact) => $"{Texts.Shown(artifact.Name)} ({artifact.Tier.Name()})";

    /// <summary>How many of which creature wait at a refugee camp; its price follows.</summary>
    public static string Refugees(RefugeeCamp camp, CreatureDefinition creature) =>
        Texts.Line("shop.refugees", ("count", camp.Available), ("creature", creature.Name));

    /// <summary>The refugee camp's answer: as many as the player can pay for.</summary>
    public static string Hire(int count) => Texts.Line("shop.hire", ("count", count));

    /// <summary>A hero whose town's alignment gives the altar nothing (ADR-079).</summary>
    public static string NothingToSacrifice(Hero hero) => Texts.Line("shop.nothing-to-sacrifice", ("hero", hero.Name));

    /// <summary>A stack laid on the altar, for its experience.</summary>
    public static string Sacrifice(CreatureStack stack, CreatureDefinition creature) =>
        Texts.Line("shop.sacrifice-stack",
            ("count", stack.Count), ("creature", creature.Name), ("experience", SacrificeRules.Experience(creature, stack.Count)));

    /// <summary>An artifact laid on the altar, for its experience.</summary>
    public static string Sacrifice(ArtifactDefinition artifact) =>
        Texts.Line("shop.sacrifice-artifact", ("artifact", artifact.Name), ("experience", SacrificeRules.Experience(artifact)));

    /// <summary>The week's rumour, told in the tavern (ADR-296).</summary>
    public static string Rumour(string rumour) => Texts.Line("shop.rumour", ("rumour", rumour));

    /// <summary>A hero the map tavern offers: its name, town and class.</summary>
    public static string Offer(HeroDefinition offer) =>
        Texts.Line("shop.hire-hero", ("hero", offer.Name), ("town", BuiltInMapObjects.TownName(offer.Town)), ("class", offer.Class.DisplayName()));

    /// <summary>Above the hero's stacks at a garrison.</summary>
    public static string GarrisonArmy(Hero hero) => Texts.Line("shop.garrison-army", ("hero", hero.Name));

    /// <summary>A stack of the hero's moved into the garrison, or one of the garrison's taken out.</summary>
    public static string MoveStack(CreatureStack stack, CreatureDefinition creature, bool toGarrison) =>
        Texts.Line(toGarrison ? Texts.Key("shop.leave-stack") : Texts.Key("shop.take-stack"), ("count", stack.Count), ("creature", creature.Name));

    /// <summary>A school with no lessons for the hero.</summary>
    public static string NothingToTeach(Hero hero) => Texts.Line("shop.nothing-to-teach", ("hero", hero.Name));

    /// <summary>What a school teaches; the price of a lesson follows.</summary>
    public static string Lessons(SkillSchool school) => Texts.Line(school.TeachesMagic ? Texts.Key("shop.teaches-magic") : Texts.Key("shop.teaches-general"));

    /// <summary>A school's lesson for the hero: the skill and the level it reaches, and whether it is learned or has no room (ADR-139).</summary>
    public static string Lesson(Hero hero, Lesson lesson)
    {
        var skill = BuiltInSkills.Get(lesson.Skill);
        var what = lesson.NewGroup
            ? Texts.Line("shop.lesson-group", ("group", BuiltInSkills.GroupOf(skill.Id).Name), ("skill", skill.Name), ("level", SkillLevel.Basic))
            : Texts.Line("shop.lesson", ("skill", skill.Name), ("level", lesson.Level));
        return SkillSchoolRules.StateOf(hero, lesson) switch
        {
            LessonState.Learned => Texts.Line("shop.lesson-learned", ("lesson", what)),
            LessonState.NoRoom => Texts.Line("shop.lesson-no-room", ("lesson", what)),
            _ => what,
        };
    }
}
