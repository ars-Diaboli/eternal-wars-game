using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>
/// The editor's warnings about map events (EVT-6 c): events that run themselves, events and variables nothing uses, an event that starts disabled
/// and that nothing enables, quests that cannot be finished and Builds that will be skipped, where it can tell. The errors that stop a map loading are
/// <see cref="MapEventRules"/>'.
/// </summary>
public static class MapEventChecks
{
    public static IReadOnlyList<MapEventProblem> Warnings(GameState state, MapEventSet set)
    {
        var warnings = new List<MapEventProblem>();
        var actions = set.Events.SelectMany(MapEventTree.Actions).ToList();
        var run = actions.OfType<RunEventAction>().Select(a => a.Event).ToHashSet(StringComparer.Ordinal);
        var enabled = actions.OfType<EnableEventAction>().Where(a => a.Enabled && a.Event is not null).Select(a => a.Event!).ToHashSet(StringComparer.Ordinal);
        foreach (var definition in set.Events)
        {
            var name = definition.Name;
            if (Cycle(set, name) is { } cycle)
            {
                warnings.Add(new(Texts.Line("event.check.runs-itself", ("event", name), ("way", string.Join(" → ", cycle)),
                    ("most", MapEventService.MaxRunDepth)), name));
            }

            var unused = definition.Kind switch
            {
                MapEventKind.Hero when !run.Contains(name) && !set.Cells.Any(c => c.Event == name) && !state.ObjectsOf<PandorasBox>().Any(b => b.Event == name) =>
                    Texts.Line("event.check.never-run", ("event", name)),
                MapEventKind.Quest when !state.ObjectsOf<QuestSite>().Any(q => q.Quest == name) => Texts.Line("event.check.quest-unused", ("event", name)),
                MapEventKind.Town or MapEventKind.Captured when definition.Towns.Count == 0 && !run.Contains(name) => Texts.Line("event.check.no-town", ("event", name)),
                _ => null,
            };
            if (unused is not null)
            {
                warnings.Add(new(unused, name));
            }

            if (!definition.Enabled && !enabled.Contains(name))
            {
                warnings.Add(new(Texts.Line("event.check.stays-disabled", ("event", name)), name));
            }

            if (MapEventTree.Actions(definition).OfType<MessageAction>().Any(m => string.IsNullOrWhiteSpace(m.Text)))
            {
                warnings.Add(new(Texts.Line("event.check.empty-message", ("event", name)), name));
            }

            warnings.AddRange(SkippedBuilds(state, definition).Select(skipped => new MapEventProblem(skipped, name)));

            for (var i = 0; i < definition.Stages.Count; i++)
            {
                if (definition.Kind == MapEventKind.Quest && Impossible(state, definition.Stages[i].Requirement) is { } reason)
                {
                    warnings.Add(new(Texts.Line("event.check.stage-impossible", ("quest", name), ("stage", i + 1), ("reason", reason)), name));
                }
            }
        }

        // A variable kept for the next map is read there.
        var read = set.Events.SelectMany(MapEventTree.Expressions).OfType<VariableExpr>().Select(v => v.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var variable in set.Variables.Keys.Where(v => !read.Contains(v) && !set.IsKept(v)).Order(StringComparer.Ordinal))
        {
            warnings.Add(new(Texts.Line("event.check.unread-variable", ("variable", variable))));
        }

        if (FavoursPeople(set) is { } favouring)
        {
            warnings.Add(new(Texts.Line("event.check.favours-people", ("event", favouring)), favouring));
        }

        return warnings;
    }

    /// <summary>
    /// The first event that favours people over computer players (ADR-101, FLOW-4 a), or null: one that gives something (anything but a plain
    /// message, a question, a stop, a variable, enabling or disabling events, removing its cell or a loss) only where its condition holds for people alone: an "if" or "while" whose condition needs "the
    /// player is a person" (a ready form with "computer may trigger" left off), the "else" of one that holds for every computer player, a quest
    /// stage that only people can meet, and the events such a branch runs. A map with one is campaign-like and not ranked.
    /// </summary>
    public static string? FavoursPeople(MapEventSet set)
    {
        foreach (var definition in set.Events)
        {
            var branches = PeopleOnly(definition.Actions)
                .Concat(definition.Stages.Where(s => NeedsPerson(s.Requirement)).Select(s => s.Actions));
            if (branches.Any(b => Gives(set, b, new HashSet<string>(StringComparer.Ordinal))))
            {
                return definition.Name;
            }
        }

        return null;
    }

    /// <summary>The branches of the actions (nested ones included) that only run for people.</summary>
    private static IEnumerable<IReadOnlyList<EventAction>> PeopleOnly(IReadOnlyList<EventAction> actions)
    {
        foreach (var action in MapEventTree.Actions(actions))
        {
            switch (action)
            {
                case IfAction branch when NeedsPerson(branch.Condition):
                    yield return branch.Then;
                    break;
                case IfAction branch when HoldsForComputers(branch.Condition):
                    yield return branch.Else;
                    break;
                case WhileAction loop when NeedsPerson(loop.Condition):
                    yield return loop.Actions;
                    break;
            }
        }
    }

    /// <summary>Whether the actions give something (with the events they run).</summary>
    private static bool Gives(MapEventSet set, IReadOnlyList<EventAction> actions, HashSet<string> seen) =>
        MapEventTree.Actions(actions).Any(a => a switch
        {
            MessageAction or QuestionAction or StopAction or IfAction or RepeatAction or WhileAction
                or SetVariableAction or EnableEventAction or RemoveCellAction or DialogueAction or EndGameAction { Won: false } => false,
            RunEventAction run => seen.Add(run.Event) && set.Find(run.Event) is { } other && Gives(set, other.Actions, seen),
            ResourceAction { Amount: NumberExpr { Value: <= 0 } } or CreaturesAction { Count: NumberExpr { Value: <= 0 } }
                or AvailableCreaturesAction { Count: NumberExpr { Value: <= 0 } } or ManaAction { Amount: NumberExpr { Value: <= 0 } }
                or MovementAction { Amount: NumberExpr { Value: <= 0 } } or ArtifactAction { Take: true } or WarMachineAction { Take: true } => false,
            MoraleAction { Morale: <= 0, Luck: <= 0 } => false,
            _ => true,
        });

    /// <summary>Whether the condition can only hold for a person (true ⇒ the player is a person).</summary>
    private static bool NeedsPerson(EventCondition condition) => condition switch
    {
        PlayerIsHumanCondition => true,
        NotCondition not => HoldsForComputers(not.Condition),
        AllCondition all => all.Conditions.Any(NeedsPerson),
        AnyCondition any => any.Conditions.Count > 0 && any.Conditions.All(NeedsPerson),
        _ => false,
    };

    /// <summary>Whether the condition holds for every computer player (a computer player ⇒ true).</summary>
    private static bool HoldsForComputers(EventCondition condition) => condition switch
    {
        NotCondition not => NeedsPerson(not.Condition),
        AllCondition all => all.Conditions.Count > 0 && all.Conditions.All(HoldsForComputers),
        AnyCondition any => any.Conditions.Any(HoldsForComputers),
        _ => false,
    };

    /// <summary>
    /// The Builds of an event that will be skipped (ADR-547), as far as the scenario tells: in each town the event names, a line's dwelling the
    /// 7-of-9 rule (ADR-030) closes, by the dwellings the town starts with and those the event's Builds before it raise. A Build under a
    /// condition counts as raised; a dwelling a building's requirement raises is not seen.
    /// </summary>
    private static IEnumerable<string> SkippedBuilds(GameState state, MapEventDefinition definition)
    {
        var builds = MapEventTree.Actions(definition).OfType<BuildAction>().ToList();
        if (builds.Count == 0)
        {
            yield break;
        }

        foreach (var town in definition.Towns.Select(id => state.FindObject(new MapObjectId(id))).OfType<Town>())
        {
            var raised = new HashSet<CreatureId>();
            int Level(Creatures.CreatureDefinition line) => raised.Contains(line.Id) ? 1 : town.DwellingLevel(line.Id);
            foreach (var build in builds)
            {
                if (TownRules.LineOf(state, town, build.Building) is not { } line || line.Id != build.Building || Level(line) > 0)
                {
                    continue;
                }

                if (TownRules.CheckDwellingChoice(state, town, line.Id, 1, Level) is null)
                {
                    raised.Add(line.Id);
                }
                else
                {
                    yield return Texts.Line("event.check.closed-dwelling", ("event", definition.Name), ("dwelling", line.Name), ("town", town.Name));
                }
            }
        }
    }

    /// <summary>The way an event runs itself through "run another event" (its name first and last), or null when it does not.</summary>
    public static IReadOnlyList<string>? Cycle(MapEventSet set, string name)
    {
        var path = new List<string> { name };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return Visit(name) ? path : null;

        bool Visit(string current)
        {
            foreach (var next in Runs(set, current))
            {
                path.Add(next);
                if (next == name || (seen.Add(next) && Visit(next)))
                {
                    return true;
                }

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }
    }

    private static IEnumerable<string> Runs(MapEventSet set, string name) =>
        set.Find(name) is { } definition
            ? MapEventTree.Actions(definition).OfType<RunEventAction>().Select(r => r.Event).Where(e => set.Find(e) is { Kind: not MapEventKind.Quest }).Distinct()
            : [];

    /// <summary>
    /// Whether the event does something only on a later day than <paramref name="day"/> (an arena map has one day, ARN-2 e): every action at its top is
    /// an "if" without an "else" whose condition the date alone makes false on that day ("day ≥ 3", a timed event's first day, "week = 2"). Quests
    /// are not checked.
    /// </summary>
    public static bool RunsOnlyAfter(MapEventDefinition definition, int day)
    {
        var date = new GameDate(day);
        return definition.Kind != MapEventKind.Quest && definition.Actions.Count > 0
            && definition.Actions.All(a => a is IfAction { Else.Count: 0 } branch && HoldsOn(branch.Condition) == false);

        // Three-valued: null when it depends on more than the date.
        bool? HoldsOn(EventCondition condition)
        {
            switch (condition)
            {
                case AllCondition { Conditions.Count: > 0 } all:
                    var parts = all.Conditions.Select(HoldsOn).ToList();
                    return parts.Contains(false) ? false : parts.All(p => p == true) ? true : null;
                case AnyCondition { Conditions.Count: > 0 } any:
                    var options = any.Conditions.Select(HoldsOn).ToList();
                    return options.Contains(true) ? true : options.All(o => o == false) ? false : null;
                case NotCondition not:
                    return !HoldsOn(not.Condition);
                case CompareCondition compare when Value(compare.Left) is { } left && Value(compare.Right) is { } right
                                                   && (UsesDate(compare.Left) || UsesDate(compare.Right)):
                    return MapEventEvaluator.Compare(left, compare.Op, right);
                default:
                    return null; // "never" (an empty "any") is not a later day
            }
        }

        int? Value(EventExpr expr) => expr switch
        {
            NumberExpr number => number.Value,
            QuantityExpr { Quantity: Quantity.Day } => date.AbsoluteDay,
            QuantityExpr { Quantity: Quantity.DayOfWeek } => date.Day,
            QuantityExpr { Quantity: Quantity.Week } => date.Week,
            QuantityExpr { Quantity: Quantity.Month } => date.Month,
            ArithmeticExpr arithmetic when Value(arithmetic.Left) is { } left && Value(arithmetic.Right) is { } right => MapEventEvaluator.Combine(arithmetic.Op switch
            {
                ArithmeticOp.Add => VariableOp.Add,
                ArithmeticOp.Subtract => VariableOp.Subtract,
                ArithmeticOp.Multiply => VariableOp.Multiply,
                _ => VariableOp.Divide,
            }, left, right),
            _ => null,
        };

        static bool UsesDate(EventExpr expr) => expr switch
        {
            QuantityExpr { Quantity: Quantity.Day or Quantity.DayOfWeek or Quantity.Week or Quantity.Month } => true,
            ArithmeticExpr arithmetic => UsesDate(arithmetic.Left) || UsesDate(arithmetic.Right),
            _ => false,
        };
    }

    /// <summary>Why the requirement can never be met on this map, when that can be told (things that do not exist, a level past the last).</summary>
    public static string? Impossible(GameState state, EventCondition condition) => condition switch
    {
        AllCondition all => all.Conditions.Select(c => Impossible(state, c)).FirstOrDefault(r => r is not null),
        AnyCondition any when any.Conditions.Count > 0 && any.Conditions.Select(c => Impossible(state, c)).ToList() is var reasons && reasons.All(r => r is not null) =>
            string.Join(" ", reasons),
        HeroIsCondition hero when !state.HeroRoster.Contains(hero.Hero) => Texts.Line("event.check.no-hero", ("hero", hero.Hero)),
        PlayerIsCondition player when player.Player < 0 || player.Player >= state.Players.Count => Texts.Line("event.check.no-player",
            ("number", player.Player + 1)),
        MonsterDefeatedCondition monster when state.FindObject(new MapObjectId(monster.Monster)) is not MonsterGuard => Texts.Line("event.check.not-a-monster", ("object", monster.Monster)),
        HeroDefeatedCondition beaten when !state.Heroes.Any(h => h.Id.Value == beaten.Hero) => Texts.Line("event.check.hero-not-there", ("hero", beaten.Hero)),
        TownOwnerCondition owner when state.FindObject(new MapObjectId(owner.Town)) is not Town => Texts.Line("event.check.not-a-town", ("object", owner.Town)),
        CompareCondition { Left: QuantityExpr quantity, Op: CompareOp.GreaterOrEqual or CompareOp.Greater or CompareOp.Equal, Right: NumberExpr { Value: > 0 } number } =>
            Unknown(state, quantity) ?? (quantity.Quantity == Quantity.HeroLevel && number.Value > ExperienceTable.LevelFor(int.MaxValue)
                ? Texts.Line("event.check.level-cap", ("level", ExperienceTable.LevelFor(int.MaxValue)))
                : null),
        _ => null,
    };

    /// <summary>A quantity of something that does not exist (which no hero or player ever has).</summary>
    private static string? Unknown(GameState state, QuantityExpr quantity) => quantity.Quantity switch
    {
        Quantity.Artifacts when quantity.Id is not { } id || !state.Artifacts.Contains(id) => Texts.Line("event.check.no-artifact", ("artifact", quantity.Id)),
        Quantity.Creatures when quantity.Id is not { } id || !state.Creatures.Contains(id) => Texts.Line("event.check.no-creature", ("creature", quantity.Id)),
        Quantity.Resource when !Enum.TryParse<ResourceType>(quantity.Id, ignoreCase: true, out _) => Texts.Line("event.check.no-resource",
            ("resource", quantity.Id)),
        Quantity.SkillLevel when quantity.Id is not { } id || !BuiltInSkills.Contains(id) => Texts.Line("event.check.no-skill", ("skill", quantity.Id)),
        _ => null,
    };
}
