using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents.Actions;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>
/// One readable line for each node of an event tree (the editor's "Events" tab, EVT-6): "If hero level ≥ 5", "Give 500 Gold", "Message: …". With a
/// game state the ids of creatures, artifacts, spells and objects become their names.
/// </summary>
public static class MapEventText
{
    public static string Describe(MapEventDefinition definition) => Texts.Line(
        definition.Enabled ? Texts.Key("event.name.enabled") : Texts.Key("event.name.disabled"),
        ("event", definition.Name), ("kind", definition.Kind.NameInSentence()));

    /// <summary>The action's line, its handler's (ADR-237).</summary>
    public static string Describe(EventAction action, GameState? state = null) => MapEventActionHandlers.For(action).Line(action, state);

    public static string Describe(EventCondition condition, GameState? state = null) => Describe(condition, state, forQuest: false);

    /// <summary>A public requirement may name catalogue entries, but never inspect live map objects or expose script variables.</summary>
    internal static string Requirement(GameState state, QuestStage stage) => Describe(stage.Requirement, state, forQuest: true);

    private static string Describe(EventCondition condition, GameState? state, bool forQuest) => condition switch
    {
        AllCondition { Conditions.Count: 0 } => Texts.Line("event.if.always"),
        AnyCondition { Conditions.Count: 0 } => Texts.Line("event.if.never"),
        AllCondition all => all.Conditions.Select(c => Grouped(c, state, forQuest)).Aggregate((a, b) => Texts.Line("event.if.and", ("first", a), ("second", b))),
        AnyCondition any => any.Conditions.Select(c => Grouped(c, state, forQuest)).Aggregate((a, b) => Texts.Line("event.if.or", ("first", a), ("second", b))),
        NotCondition not => Texts.Line("event.if.not", ("condition", Grouped(not.Condition, state, forQuest))),
        CompareCondition compare => $"{Describe(compare.Left, forQuest ? state : null)} {Symbol(compare.Op)} {Describe(compare.Right, forQuest ? state : null)}",
        HeroIsCondition hero => Texts.Line(
            "event.if.hero", ("hero", state is not null && state.HeroRoster.Contains(hero.Hero) ? state.HeroRoster.Get(hero.Hero).Name : hero.Hero)),
        HeroClassCondition { Town: { } town } kind => Texts.Line(
            "event.if.hero-type-of", ("type", kind.Class.DisplayName()), ("town", Objects.BuiltInMapObjects.TownName(town))),
        HeroClassCondition kind => Texts.Line("event.if.hero-type", ("type", kind.Class.DisplayName())),
        PlayerIsCondition player => Texts.Line("event.if.player", ("number", player.Player + 1)),
        PlayerIsHumanCondition => Texts.Line("event.if.person"),
        FactionCondition faction => Texts.Line("event.if.faction", ("town", Objects.BuiltInMapObjects.TownName(faction.Town))),
        TeamCondition team => Texts.Line("event.if.team", ("team", team.Team + 1)),
        AllyCondition ally => Texts.Line("event.if.ally", ("number", ally.Player + 1)),
        TownOwnerCondition { Owner: { } slot } owner => Texts.Line(
            "event.if.town-owned", ("town", Object(owner.Town, forQuest ? null : state)), ("number", slot + 1)),
        TownOwnerCondition owner => Texts.Line("event.if.town-neutral", ("town", Object(owner.Town, forQuest ? null : state))),
        MonsterDefeatedCondition { Player: { } slot } monster => Texts.Line(
            "event.if.monster-beaten-by", ("monster", Object(monster.Monster, forQuest ? null : state)), ("number", slot + 1)),
        MonsterDefeatedCondition monster => Texts.Line("event.if.monster-beaten", ("monster", Object(monster.Monster, forQuest ? null : state))),
        HeroDefeatedCondition { Player: { } slot } hero => Texts.Line("event.if.hero-beaten-by", ("hero", hero.Hero), ("number", slot + 1)),
        HeroDefeatedCondition hero => Texts.Line("event.if.hero-beaten", ("hero", hero.Hero)),
        _ => condition.GetType().Name,
    };

    /// <summary>An object a condition names by id: with a game state, its name and id when it has a name (ADR-257), else the id.</summary>
    private static string Object(int id, GameState? state) =>
        state?.FindObject(new Common.MapObjectId(id))?.Name is { } name ? $"{Texts.Shown(name)} (#{id})" : id.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string Describe(EventExpr expr) => Describe(expr, null);

    private static string Describe(EventExpr expr, GameState? catalog) => expr switch
    {
        NumberExpr number => number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
        VariableExpr variable => catalog is null ? variable.Name : Texts.Line("quests.visit-check"),
        RandomExpr random => Texts.Line("event.value.random", ("min", random.Min), ("max", random.Max)),
        ArithmeticExpr arithmetic => $"({Describe(arithmetic.Left, catalog)} {arithmetic.Op switch
        {
            ArithmeticOp.Add => "+",
            ArithmeticOp.Subtract => "−",
            ArithmeticOp.Multiply => "×",
            _ => "÷",
        }} {Describe(arithmetic.Right, catalog)})",
        QuantityExpr quantity => Describe(quantity, catalog),
        _ => expr.GetType().Name,
    };

    private static string Describe(QuantityExpr quantity, GameState? catalog) => quantity.Quantity switch
    {
        Quantity.Resource => Texts.Line("event.value.resource",
            ("resource", Enum.TryParse<Economy.ResourceType>(quantity.Id, ignoreCase: true, out var resource) ? resource.NameInSentence() : quantity.Id)),
        Quantity.Creatures => Texts.Line("event.value.creatures",
            ("creature", catalog is not null && quantity.Id is { } id && catalog.Creatures.TryGet(id, out var unit) ? unit.Name : quantity.Id)),
        Quantity.Artifacts => Texts.Line("event.value.artifacts",
            ("artifact", catalog is not null && quantity.Id is { } id && catalog.Artifacts.TryGet(id, out var item) ? item.Name : quantity.Id)),
        Quantity.SkillLevel => Texts.Line("event.value.skill",
            ("skill", catalog is not null && quantity.Id is { } id && BuiltInSkills.Contains(id) ? BuiltInSkills.Get(id).Name : quantity.Id)),
        var other => other.NameInSentence(),
    };

    private static string Grouped(EventCondition condition, GameState? state, bool forQuest)
    {
        var text = Describe(condition, state, forQuest);
        return condition is AllCondition { Conditions.Count: > 1 } or AnyCondition { Conditions.Count: > 1 } ? $"({text})" : text;
    }

    private static string Symbol(CompareOp op) => op switch
    {
        CompareOp.Equal => "=",
        CompareOp.NotEqual => "≠",
        CompareOp.Less => "<",
        CompareOp.LessOrEqual => "≤",
        CompareOp.Greater => ">",
        _ => "≥",
    };

    /// <summary>A text on one line, cut to 48 characters.</summary>
    internal static string Short(string text)
    {
        var line = text.ReplaceLineEndings(" ");
        return line.Length <= 48 ? line : line[..47] + "…";
    }
}
