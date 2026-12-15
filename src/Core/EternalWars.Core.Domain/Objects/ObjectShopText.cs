using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The words of a map object's service panel (ADR-068, ADR-079, ADR-082, ADR-139, ADR-453): what the object offers, its rows and the status of
/// the last command. Why a row cannot be taken is <see cref="ObjectShopRules"/>'.
/// </summary>
public static class ObjectShopText
{
    /// <summary>A hill fort's offer, from its rule values.</summary>
    public static string HillFort => $"Upgrades stacks of tiers 1–{HillFortRules.MaxTier} for {HillFortRules.CostPercent} % of the upgrade price.";

    /// <summary>A War Machine Factory's offer.</summary>
    public const string Factory = "War machines at the blacksmith's prices.";

    /// <summary>An artifact merchant's offer (MAP-33: twice the worth, a new stock each month).</summary>
    public const string Merchant = "Artifacts for twice their worth; new stock on the first day of every month.";

    /// <summary>An artifact merchant's slot sold this month.</summary>
    public const string Sold = "(sold)";

    /// <summary>A refugee camp without creatures.</summary>
    public const string NoRefugees = "No refugees this week.";

    /// <summary>After a refugee camp's price: the price is of one creature.</summary>
    public const string Each = " each";

    /// <summary>A map tavern's offer (ADR-070, ADR-071).</summary>
    public const string Tavern = "Heroes of any faction, the same for every player; a new pool every week.";

    /// <summary>Above the garrison's own troops.</summary>
    public const string GarrisonTroops = "In the garrison:";

    /// <summary>After a school's price: the price is of one lesson.</summary>
    public const string ALesson = " a lesson";

    /// <summary>The panel's title: the object and the hero at it.</summary>
    public static string Title(MapObject mapObject, Hero hero) => $"{mapObject.Definition.Name}: {hero.Name}";

    /// <summary>What the last command said: nothing when it was done, else its refusal.</summary>
    public static string Status(CommandResult result) => result.IsAccepted ? "" : $"Refused: {result.Error}";

    /// <summary>A stack a hill fort upgrades, and what it becomes.</summary>
    public static string Upgrade(CreatureStack stack, CreatureDefinition creature, CreatureDefinition upgraded) =>
        $"{stack.Count} × {creature.Name} → {upgraded.Name}";

    /// <summary>A stack a hill fort does not upgrade.</summary>
    public static string NoUpgrade(CreatureStack stack, CreatureDefinition creature) => $"{stack.Count} × {creature.Name}: cannot be upgraded here";

    /// <summary>A machine the factory sells, or the hero has already.</summary>
    public static string Machine(string name, bool owned) => owned ? $"{name} (owned)" : $"Buy {name}";

    /// <summary>An artifact the merchant sells.</summary>
    public static string Artifact(ArtifactDefinition artifact) => $"{artifact.Name} ({artifact.Tier})";

    /// <summary>How many of which creature wait at a refugee camp; its price follows.</summary>
    public static string Refugees(RefugeeCamp camp, CreatureDefinition creature) => $"{camp.Available} {creature.Name} wait here,";

    /// <summary>The refugee camp's answer: as many as the player can pay for.</summary>
    public static string Hire(int count) => $"Hire {count}";

    /// <summary>A hero whose town's alignment gives the altar nothing (ADR-079).</summary>
    public static string NothingToSacrifice(Hero hero) => $"{hero.Name} has nothing the altar accepts.";

    /// <summary>A stack laid on the altar, for its experience.</summary>
    public static string Sacrifice(CreatureStack stack, CreatureDefinition creature) =>
        $"Sacrifice {stack.Count} × {creature.Name}: {SacrificeRules.Experience(creature, stack.Count)} experience";

    /// <summary>An artifact laid on the altar, for its experience.</summary>
    public static string Sacrifice(ArtifactDefinition artifact) => $"Sacrifice {artifact.Name}: {SacrificeRules.Experience(artifact)} experience";

    /// <summary>The week's rumour, told in the tavern (ADR-296).</summary>
    public static string Rumour(string rumour) => $"Rumour has it: {rumour}";

    /// <summary>A hero the map tavern offers: its name, town and class.</summary>
    public static string Offer(HeroDefinition offer) => $"Hire {offer.Name} ({BuiltInMapObjects.TownName(offer.Town)}, {offer.Class.DisplayName()})";

    /// <summary>Above the hero's stacks at a garrison.</summary>
    public static string GarrisonArmy(Hero hero) => $"{hero.Name}'s army (a hero keeps one stack):";

    /// <summary>A stack of the hero's moved into the garrison, or one of the garrison's taken out.</summary>
    public static string MoveStack(CreatureStack stack, CreatureDefinition creature, bool toGarrison) =>
        $"{(toGarrison ? "Leave" : "Take")} {stack.Count} × {creature.Name}";

    /// <summary>A school with no lessons for the hero.</summary>
    public static string NothingToTeach(Hero hero) => $"Nothing to teach {hero.Name}.";

    /// <summary>What a school teaches; the price of a lesson follows.</summary>
    public static string Lessons(SkillSchool school) => $"{(school.TeachesMagic ? "The magic schools" : "The general skill groups")}:";

    /// <summary>A school's lesson for the hero: the skill and the level it reaches, and whether it is learned or has no room (ADR-139).</summary>
    public static string Lesson(Hero hero, Lesson lesson)
    {
        var skill = BuiltInSkills.Get(lesson.Skill);
        var what = lesson.NewGroup ? $"New group {BuiltInSkills.GroupOf(skill.Id).Name}: {skill.Name} (Basic)" : $"{skill.Name} to {lesson.Level}";
        return SkillSchoolRules.StateOf(hero, lesson) switch
        {
            LessonState.Learned => $"{what} (learned)",
            LessonState.NoRoom => $"{what} (no room for another group)",
            _ => what,
        };
    }
}
