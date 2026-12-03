using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// Why the hero on a map object's entrance cannot do what its panel offers (ADR-453), or null when it can: the refusals of
/// <see cref="ObjectShopService"/>'s commands, which the panel shows as they are. That the hero stands at the object is the command's.
/// </summary>
public static class ObjectShopRules
{
    /// <summary>A slot of the hero's army or the garrison that holds no stack.</summary>
    public const string EmptySlot = "The slot is empty.";

    /// <summary>The refusal of a hero that is not the garrison's owner's.</summary>
    public const string NotTheGarrisonOwner = "Only the garrison's owner moves troops in or out.";

    /// <summary>A hill fort upgrades none but a stack of tiers 1–<see cref="HillFortRules.MaxTier"/> with an upgrade.</summary>
    public static string NotUpgradedAtHillFort => $"Only stacks of tiers 1–{HillFortRules.MaxTier} that have an upgrade are upgraded here.";

    /// <summary>The refusal of a purchase the gold does not cover.</summary>
    private const string NotEnoughGold = "Not enough gold.";

    /// <summary>Why the hero cannot upgrade the stack of <paramref name="slot"/> at a hill fort (ADR-068, MAP-11).</summary>
    public static string? CheckUpgrade(GameState state, Hero hero, int slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        if ((Army.IsValidSlot(slot) ? hero.Army[slot] : null) is not { } stack)
        {
            return EmptySlot;
        }

        return HillFortRules.UpgradeOf(state.Creatures, stack.Creature) is null
            ? NotUpgradedAtHillFort
            : Pays(state, hero, HillFortRules.Cost(state.Creatures, stack), EconomyService.NotEnough);
    }

    /// <summary>Why the hero cannot buy the machine of <paramref name="slot"/> at a War Machine Factory (ADR-068, MAP-13).</summary>
    public static string? CheckBuyMachine(GameState state, Hero hero, WarMachineSlot slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        return hero.WarMachines.Contains(slot) ? $"{hero.Name} already has that machine." : Pays(state, hero, WarMachines.Cost(slot), NotEnoughGold);
    }

    /// <summary>Why the hero cannot buy the artifact of <paramref name="slot"/> from the merchant (ADR-079, MAP-33).</summary>
    public static string? CheckBuyArtifact(GameState state, Hero hero, ArtifactMerchant merchant, int slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(merchant);
        if ((slot >= 0 && slot < merchant.Stock.Count ? merchant.Stock[slot] : null) is not { } artifact)
        {
            return "Nothing is for sale in that slot.";
        }

        return hero.Artifacts.BackpackFull
            ? $"{hero.Name}'s backpack is full."
            : Pays(state, hero, ArtifactMerchantRules.Price(state.Artifacts.Get(artifact)), NotEnoughGold);
    }

    /// <summary>Why the hero cannot recruit <paramref name="count"/> of the refugee camp's creatures (ADR-079, MAP-30).</summary>
    public static string? CheckRecruitRefugees(GameState state, Hero hero, RefugeeCamp camp, int count)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(camp);
        if (camp.Creature is not { } id || count < 1 || count > camp.Available)
        {
            return $"Only {camp.Available} creatures wait here.";
        }

        var creature = state.Creatures.Get(id);
        return hero.Army.CanAccept(id) ? Pays(state, hero, creature.Cost * count, EconomyService.NotEnough) : $"{hero.Name} has no free slot for {creature.Name}.";
    }

    /// <summary>
    /// Why the hero cannot hire <paramref name="heroId"/> at the map tavern (ADR-070, ADR-071): an offer of this week, the hero limit, a free cell
    /// next to the entrance and the price.
    /// </summary>
    public static string? CheckHire(GameState state, Hero hero, MapTavern tavern, Common.HeroTypeId heroId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(tavern);
        if (MapTavernRules.Offers(state, tavern).All(h => h.Id != heroId))
        {
            return $"{heroId} is not offered here this week.";
        }

        if (state.HeroLimitReached(hero.Owner))
        {
            return TavernRules.LimitRefusal(state, hero.Owner);
        }

        return MapTavernRules.Arrival(state, tavern) is null
            ? "There is no free cell next to the tavern."
            : Pays(state, hero, TavernRules.HeroCost, $"A hero costs {TavernRules.HeroCost}.");
    }

    /// <summary>Why <paramref name="player"/>'s heroes cannot move troops in or out of the garrison (ADR-070): it is not the owner.</summary>
    public static string? CheckGarrisonOwner(MapGarrison garrison, PlayerId player)
    {
        ArgumentNullException.ThrowIfNull(garrison);
        return garrison.Owner == player ? null : NotTheGarrisonOwner;
    }

    /// <summary>
    /// Why the hero cannot move the stack of <paramref name="slot"/> into the garrison (<paramref name="toGarrison"/>) or out of it (ADR-070): the
    /// hero keeps at least one stack, and the stack needs one of the same creature or a free slot.
    /// </summary>
    public static string? CheckMoveGarrisonStack(Hero hero, MapGarrison garrison, int slot, bool toGarrison)
    {
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(garrison);
        if (CheckGarrisonOwner(garrison, hero.Owner) is { } notTheOwner)
        {
            return notTheOwner;
        }

        var (from, to) = toGarrison ? (hero.Army, garrison.Troops) : (garrison.Troops, hero.Army);
        if ((Army.IsValidSlot(slot) ? from[slot] : null) is not { } stack)
        {
            return EmptySlot;
        }

        if (toGarrison && hero.Army.Stacks.Count() == 1)
        {
            return $"{hero.Name} must keep at least one stack.";
        }

        return to.CanAccept(stack.Creature) ? null : "There is no free slot for that stack.";
    }

    /// <summary>Why the hero cannot take the school's lesson in <paramref name="skill"/> (ADR-139): offered to it, not learned, room for its group, the price.</summary>
    public static string? CheckLesson(GameState state, Hero hero, SkillSchool school, SkillId skill)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(school);
        if (SkillSchoolRules.LessonsOf(school, hero.Id).FirstOrDefault(l => l.Skill == skill) is not { } lesson)
        {
            return $"The {school.Definition.Name.ToLowerInvariant()} does not offer {hero.Name} that skill.";
        }

        return SkillSchoolRules.StateOf(hero, lesson) switch
        {
            LessonState.Learned => $"{hero.Name} knows {BuiltInSkills.Get(skill).Name} at that level already.",
            LessonState.NoRoom => $"{hero.Name} learns at most {HeroSkills.MaxGroups} skill groups.",
            _ => Pays(state, hero, SkillSchoolRules.Price, EconomyService.NotEnough),
        };
    }

    /// <summary><paramref name="refusal"/> when the hero's player cannot pay <paramref name="price"/>, else null.</summary>
    private static string? Pays(GameState state, Hero hero, ResourceSet price, string refusal) =>
        state.GetPlayer(hero.Owner).Resources.CanAfford(price) ? null : refusal;
}
