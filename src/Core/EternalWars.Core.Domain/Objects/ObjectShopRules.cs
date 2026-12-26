using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// Why the hero on a map object's entrance cannot do what its panel offers (ADR-453), or null when it can: the refusals of
/// <see cref="ObjectShopService"/>'s commands, which the panel shows as they are. That the hero stands at the object is the command's.
/// </summary>
public static class ObjectShopRules
{
    /// <summary>A slot of the hero's army or the garrison that holds no stack.</summary>
    public static KeyedLine EmptySlot { get; } = KeyedLine.Of("refusal.slot-empty");

    /// <summary>The refusal of a hero that is not the garrison's owner's.</summary>
    public static KeyedLine NotTheGarrisonOwner { get; } = KeyedLine.Of("refusal.garrison.not-owner");

    /// <summary>A hill fort upgrades none but a stack of tiers 1–<see cref="HillFortRules.MaxTier"/> with an upgrade.</summary>
    public static KeyedLine NotUpgradedAtHillFort => KeyedLine.Of("refusal.hill-fort.tiers", ("tier", HillFortRules.MaxTier));

    /// <summary>The refusal of a purchase the gold does not cover.</summary>
    private static KeyedLine NotEnoughGold { get; } = KeyedLine.Of("refusal.not-enough-gold");

    /// <summary>Why the hero cannot upgrade the stack of <paramref name="slot"/> at a hill fort (ADR-068, MAP-11).</summary>
    public static KeyedLine? CheckUpgrade(GameState state, Hero hero, int slot)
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
    public static KeyedLine? CheckBuyMachine(GameState state, Hero hero, WarMachineSlot slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        return hero.WarMachines.Contains(slot) ? KeyedLine.Of("refusal.machine.has-that", ("hero", hero.Name))
            : Pays(state, hero, WarMachines.Cost(slot), NotEnoughGold);
    }

    /// <summary>Why the hero cannot buy the artifact of <paramref name="slot"/> from the merchant (ADR-079, MAP-33).</summary>
    public static KeyedLine? CheckBuyArtifact(GameState state, Hero hero, ArtifactMerchant merchant, int slot)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(merchant);
        if ((slot >= 0 && slot < merchant.Stock.Count ? merchant.Stock[slot] : null) is not { } artifact)
        {
            return KeyedLine.Of("refusal.merchant.nothing");
        }

        return hero.Artifacts.BackpackFull
            ? KeyedLine.Of("refusal.backpack-full", ("hero", hero.Name))
            : Pays(state, hero, ArtifactMerchantRules.Price(state.Artifacts.Get(artifact)), NotEnoughGold);
    }

    /// <summary>Why the hero cannot recruit <paramref name="count"/> of the refugee camp's creatures (ADR-079, MAP-30).</summary>
    public static KeyedLine? CheckRecruitRefugees(GameState state, Hero hero, RefugeeCamp camp, int count)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(camp);
        if (camp.Creature is not { } id || count < 1 || count > camp.Available)
        {
            return KeyedLine.Plural("refusal.creatures-waiting", camp.Available);
        }

        var creature = state.Creatures.Get(id);
        return hero.Army.CanAccept(id) ? Pays(state, hero, creature.Cost * count, EconomyService.NotEnough)
            : KeyedLine.Of("refusal.no-slot-for", ("hero", hero.Name), ("creature", creature.Name));
    }

    /// <summary>
    /// Why the hero cannot hire <paramref name="heroId"/> at the map tavern (ADR-070, ADR-071): an offer of this week, the hero limit, a free cell
    /// next to the entrance and the price.
    /// </summary>
    public static KeyedLine? CheckHire(GameState state, Hero hero, MapTavern tavern, Common.HeroTypeId heroId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(tavern);
        if (MapTavernRules.Offers(state, tavern).All(h => h.Id != heroId))
        {
            return KeyedLine.Of("refusal.map-tavern.not-offered", ("hero", heroId));
        }

        if (state.HeroLimitReached(hero.Owner))
        {
            return TavernRules.LimitRefusal(state, hero.Owner);
        }

        return MapTavernRules.Arrival(state, tavern) is null
            ? KeyedLine.Of("refusal.map-tavern.no-cell")
            : Pays(state, hero, TavernRules.HeroCost, KeyedLine.Of("refusal.map-tavern.price", ("price", ResourceProviderRules.Line(TavernRules.HeroCost))));
    }

    /// <summary>Why <paramref name="player"/>'s heroes cannot move troops in or out of the garrison (ADR-070): it is not the owner.</summary>
    public static KeyedLine? CheckGarrisonOwner(MapGarrison garrison, PlayerId player)
    {
        ArgumentNullException.ThrowIfNull(garrison);
        return garrison.Owner == player ? null : NotTheGarrisonOwner;
    }

    /// <summary>
    /// Why the hero cannot move the stack of <paramref name="slot"/> into the garrison (<paramref name="toGarrison"/>) or out of it (ADR-070): the
    /// hero keeps at least one stack, and the stack needs one of the same creature or a free slot.
    /// </summary>
    public static KeyedLine? CheckMoveGarrisonStack(Hero hero, MapGarrison garrison, int slot, bool toGarrison)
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
            return KeyedLine.Of("refusal.hero-keeps-stack", ("hero", hero.Name));
        }

        return to.CanAccept(stack.Creature) ? null : KeyedLine.Of("refusal.garrison.no-slot");
    }

    /// <summary>Why the hero cannot take the school's lesson in <paramref name="skill"/> (ADR-139): offered to it, not learned, room for its group, the price.</summary>
    public static KeyedLine? CheckLesson(GameState state, Hero hero, SkillSchool school, SkillId skill)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        ArgumentNullException.ThrowIfNull(school);
        if (SkillSchoolRules.LessonsOf(school, hero.Id).FirstOrDefault(l => l.Skill == skill) is not { } lesson)
        {
            return KeyedLine.Of("refusal.school.not-offered", ("school", KeyedLine.NameInSentence(school.Definition.Name)), ("hero", hero.Name));
        }

        return SkillSchoolRules.StateOf(hero, lesson) switch
        {
            LessonState.Learned => KeyedLine.Of("refusal.school.known", ("hero", hero.Name), ("skill", BuiltInSkills.Get(skill).Name)),
            LessonState.NoRoom => KeyedLine.Of("refusal.school.no-room", ("hero", hero.Name), ("groups", HeroSkills.MaxGroups)),
            _ => Pays(state, hero, SkillSchoolRules.Price, EconomyService.NotEnough),
        };
    }

    /// <summary><paramref name="refusal"/> when the hero's player cannot pay <paramref name="price"/>, else null.</summary>
    private static KeyedLine? Pays(GameState state, Hero hero, ResourceSet price, KeyedLine refusal) =>
        state.GetPlayer(hero.Owner).Resources.CanAfford(price) ? null : refusal;
}
