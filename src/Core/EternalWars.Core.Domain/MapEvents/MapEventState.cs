using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.MapEvents.Actions;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>
/// The map events of a game (ADR-115): the author's <see cref="Set"/>, and what changes while it runs (variables, enabled events, removed cells,
/// the "defeated by" records), and the events running or waiting to run (<see cref="Runs"/>, <see cref="Current"/>), which
/// <see cref="MapEventService"/> drives. The runs are a turn's (<see cref="MapEventQueue"/>): on a simultaneous day each person's own (ADR-366).
/// </summary>
public sealed class MapEventState
{
    private readonly MapEventQueue _shared;
    private readonly Func<MapEventQueue> _active;

    /// <summary>Map events whose runs are all in one queue (a scenario not started).</summary>
    public MapEventState()
        : this(null, null)
    {
    }

    /// <summary>
    /// Map events whose runs are those of the turn the game is in (<paramref name="active"/>); <paramref name="shared"/> is the one of the days
    /// played turn by turn, which <see cref="Describe()"/> tells.
    /// </summary>
    internal MapEventState(MapEventQueue? shared, Func<MapEventQueue>? active)
    {
        _shared = shared ?? new MapEventQueue();
        _active = active ?? (() => _shared);
    }

    private readonly Dictionary<string, int> _variables = new(StringComparer.Ordinal);
    private readonly HashSet<string> _disabled = new(StringComparer.Ordinal);
    private readonly Dictionary<MapPosition, string> _cells = [];
    private readonly Dictionary<MapObjectId, PlayerId> _monstersDefeated = [];
    private readonly Dictionary<HeroId, PlayerId> _heroesDefeated = [];
    private readonly Dictionary<PlayerId, List<QuestLogEntry>> _questLogs = [];
    // History for presentation only. Replayed from the same completions, outside the active log and its save digest.
    private readonly Dictionary<PlayerId, List<QuestLogEntry>> _failed = [];
    private readonly Dictionary<MapObjectId, (string Name, bool IsBarrier)> _sites = [];

    public MapEventSet Set { get; private set; } = MapEventSet.Empty;

    public IReadOnlyDictionary<string, int> Variables => _variables;

    /// <summary>The event cells still on the map, by position.</summary>
    public IReadOnlyDictionary<MapPosition, string> Cells => _cells;

    /// <summary>The monsters an event names, and who beat them (EVT-3 e: only those an event names are recorded).</summary>
    public IReadOnlyDictionary<MapObjectId, PlayerId> MonstersDefeated => _monstersDefeated;

    public IReadOnlyDictionary<HeroId, PlayerId> HeroesDefeated => _heroesDefeated;

    /// <summary>Monsters and heroes some condition names: their defeats are recorded.</summary>
    internal HashSet<MapObjectId> WatchedMonsters { get; } = [];

    internal HashSet<HeroId> WatchedHeroes { get; } = [];

    /// <summary>The events waiting to run, in order (the turn's).</summary>
    internal Queue<MapEventRun> Runs => _active().Runs;

    /// <summary>
    /// Queues the hero event <paramref name="name"/> for the hero (a step onto its <paramref name="cell"/>, or an opened Pandora's Box, MAP-35);
    /// it runs once nothing is pending. A name that is no hero event queues nothing; false then.
    /// </summary>
    internal bool QueueHeroEvent(string name, Heroes.Hero hero, MapPosition? cell = null)
    {
        if (Set.Find(name) is not { Kind: MapEventKind.Hero } definition)
        {
            return false;
        }

        Runs.Enqueue(new MapEventRun(definition, hero.Owner, hero.Id, null, cell, startOfTurn: false));
        return true;
    }

    /// <summary>The event running now (perhaps waiting for an answer or a battle), or null (the turn's).</summary>
    internal MapEventRun? Current
    {
        get => _active().Current;
        set => _active().Current = value;
    }

    /// <summary>The battle being fought, as it began (for the "defeated by" records), or null (the turn's).</summary>
    internal MapEventFight? Fight
    {
        get => _active().Fight;
        set => _active().Fight = value;
    }

    /// <summary>The player's quest log (EVT-5): the quests its heroes were shown, in the order they were first shown; empty for none.</summary>
    public IReadOnlyList<QuestLogEntry> QuestLog(PlayerId player) => _questLogs.TryGetValue(player, out var log) ? log : [];

    internal IReadOnlyList<QuestLogEntry> FailedStages(PlayerId player) => _failed.TryGetValue(player, out var log) ? log : [];

    // Keep the label and type after a completed guard leaves. Navigation still needs the viewer's memory.
    internal (string Name, bool IsBarrier) OfferedAt(MapObjectId site) => _sites[site];

    /// <summary>The text a quest log entry shows: its stage's proposal (the completed quest's last one).</summary>
    public string QuestText(QuestLogEntry entry) =>
        Set.Find(entry.Quest) is { Stages: { Count: > 0 } stages } ? stages[Math.Min(entry.Stage, stages.Count - 1)].Proposal : "";

    public bool IsEnabled(string name) => !_disabled.Contains(name);

    public int Variable(string name) => _variables.GetValueOrDefault(name);

    /// <summary>
    /// What a campaign carries to the next map (EVT-1 f, FLOW-1): the current values of the variables "kept for the next map"
    /// (<see cref="MapEventSet.KeptVariables"/>), by name; empty for a map without them.
    /// </summary>
    public IReadOnlyDictionary<string, int> CampaignVariables =>
        Set.KeptVariables.Where(_variables.ContainsKey).Distinct(StringComparer.Ordinal).ToDictionary(v => v, v => _variables[v], StringComparer.Ordinal);

    /// <summary>
    /// Loads the author's events (before the game starts); the variables take their starting values, those "taken from the last map" the value
    /// <paramref name="carried"/> holds for them, when it holds one.
    /// </summary>
    internal void Load(MapEventSet set, IReadOnlyDictionary<string, int>? carried = null)
    {
        Set = set;
        _variables.Clear();
        _disabled.Clear();
        _cells.Clear();
        _questLogs.Clear();
        _failed.Clear();
        _sites.Clear();
        Runs.Clear();
        Current = null;
        foreach (var (name, value) in set.Variables)
        {
            _variables[name] = set.IsTaken(name) && carried is not null && carried.TryGetValue(name, out var from) ? from : value;
        }

        foreach (var definition in set.Events.Where(e => !e.Enabled))
        {
            _disabled.Add(definition.Name);
        }

        foreach (var cell in set.Cells)
        {
            _cells[cell.Position] = cell.Event;
        }

        WatchedMonsters.Clear();
        WatchedHeroes.Clear();
        foreach (var condition in set.Events.SelectMany(MapEventTree.Conditions))
        {
            switch (condition)
            {
                case MonsterDefeatedCondition monster:
                    WatchedMonsters.Add(new MapObjectId(monster.Monster));
                    break;
                case HeroDefeatedCondition hero:
                    WatchedHeroes.Add(new HeroId(hero.Hero));
                    break;
            }
        }
    }

    internal void SetVariable(string name, int value) => _variables[name] = value;

    internal void SetEnabled(string name, bool enabled)
    {
        if (enabled)
        {
            _disabled.Remove(name);
        }
        else
        {
            _disabled.Add(name);
        }
    }

    internal bool RemoveCell(MapPosition position) => _cells.Remove(position);

    /// <summary>Writes the player's entry for the quest object (a new one goes last); false when it was already so.</summary>
    internal bool SetQuestLog(PlayerId player, QuestLogEntry entry, Objects.QuestSite site)
    {
        _sites.TryAdd(entry.Site, (site.Definition.Name, site.IsBarrier));
        if (!_questLogs.TryGetValue(player, out var log))
        {
            _questLogs[player] = log = [];
        }

        var index = log.FindIndex(e => e.Site == entry.Site);
        if (index >= 0 && log[index] == entry)
        {
            return false;
        }

        if (index >= 0)
        {
            log[index] = entry;
        }
        else
        {
            log.Add(entry);
        }

        return true;
    }

    /// <summary>Archive the exact stage each rival knew before another player advanced the quest (ADR-687).</summary>
    internal List<PlayerId> FailOpenQuestEntries(MapObjectId site, PlayerId except)
    {
        var changed = new List<PlayerId>();
        foreach (var (player, log) in _questLogs.OrderBy(l => l.Key.Value))
        {
            if (player != except && log.Find(e => e.Site == site && !e.Done) is { } entry)
            {
                if (!_failed.TryGetValue(player, out var history))
                {
                    _failed[player] = history = [];
                }

                history.Add(entry);
                log.Remove(entry);
                changed.Add(player);
            }
        }

        return changed;
    }

    internal void RecordMonsterDefeat(MapObjectId monster, PlayerId by) => _monstersDefeated.TryAdd(monster, by);

    internal void RecordHeroDefeat(HeroId hero, PlayerId by) => _heroesDefeated.TryAdd(hero, by);

    /// <summary>
    /// The digest line (empty for a map without events, so older replays keep their digests); the running events only while there are any.
    /// The fight record is not in it: it is the battle's, which the digest has.
    /// </summary>
    internal string Describe() => Describe(_shared);

    /// <summary>The digest's text with <paramref name="runs"/> as the running and waiting events (an older digest's one queue).</summary>
    internal string Describe(MapEventQueue runs) =>
        Set.IsEmpty
            ? ""
            : $"variables {string.Join(',', _variables.OrderBy(v => v.Key, StringComparer.Ordinal).Select(v => $"{v.Key}={v.Value}"))} "
              + $"disabled {string.Join(',', _disabled.Order(StringComparer.Ordinal))} cells {_cells.Count} "
              + $"monsters {string.Join(',', _monstersDefeated.OrderBy(m => m.Key.Value).Select(m => $"{m.Key.Value}:{m.Value.Value}"))} "
              + $"heroes {string.Join(',', _heroesDefeated.OrderBy(h => h.Key.Value).Select(h => $"{h.Key.Value}:{h.Value.Value}"))}"
              + (_questLogs.Count == 0 ? "" : $" quests {string.Join(';', _questLogs.OrderBy(l => l.Key.Value).Select(l => $"{l.Key.Value}:{string.Join(',', l.Value.Select(e => $"{e.Site.Value}/{e.Stage}{(e.Done ? "!" : "")}"))}"))}")
              + runs.Describe();
}

/// <summary>
/// The map events of one turn (ADR-115, ADR-366): the one running (perhaps waiting for an answer or a battle), those waiting to run and the battle
/// being fought. A day played turn by turn has one; on a simultaneous day each person's turn has its own, so one person's question or battle does
/// not hold another's events.
/// </summary>
internal sealed class MapEventQueue
{
    /// <summary>The events waiting to run, in order.</summary>
    public Queue<MapEventRun> Runs { get; } = new();

    /// <summary>The event running now, or null.</summary>
    public MapEventRun? Current { get; set; }

    /// <summary>The battle being fought, as it began (for the "defeated by" records), or null.</summary>
    public MapEventFight? Fight { get; set; }

    /// <summary>Whether no event runs or waits, and no battle is being fought.</summary>
    public bool IsIdle => Current is null && Runs.Count == 0 && Fight is null;

    /// <summary>The digest's words for the running and waiting events (empty for none).</summary>
    public string Describe() =>
        (Current is null ? "" : $" running {Current.Describe()}")
        + (Runs.Count == 0 ? "" : $" queued {string.Join(" | ", Runs.Select(r => r.Describe()))}");
}

/// <summary>Walks an event tree.</summary>
public static class MapEventTree
{
    /// <summary>Every action of the list, nested ones included (branches, answers, rewards), depth first.</summary>
    public static IEnumerable<EventAction> Actions(IReadOnlyList<EventAction> actions)
    {
        foreach (var action in actions)
        {
            yield return action;
            foreach (var inner in MapEventActionHandlers.For(action).Lists(action).SelectMany(Actions))
            {
                yield return inner;
            }
        }
    }

    /// <summary>Every action of the event, its quest stages' included, nested ones included.</summary>
    public static IEnumerable<EventAction> Actions(MapEventDefinition definition) =>
        Actions(definition.Actions).Concat(definition.Stages.SelectMany(s => Actions(s.Actions)));

    /// <summary>Every condition of the event, its quest stages' requirements and actions included.</summary>
    public static IEnumerable<EventCondition> Conditions(MapEventDefinition definition) =>
        Conditions(definition.Actions).Concat(definition.Stages.SelectMany(s => Flatten(s.Requirement).Concat(Conditions(s.Actions))));

    /// <summary>Every expression of the event, its quest stages' included.</summary>
    public static IEnumerable<EventExpr> Expressions(MapEventDefinition definition) =>
        Expressions(definition.Actions).Concat(definition.Stages.SelectMany(s => RequirementExpressions(s).Concat(Expressions(s.Actions))));

    /// <summary>Every expression of a quest stage's requirement (none may be random: routes test it).</summary>
    public static IEnumerable<EventExpr> RequirementExpressions(QuestStage stage) =>
        Flatten(stage.Requirement).OfType<CompareCondition>().SelectMany(c => new[] { c.Left, c.Right }).SelectMany(Flatten);

    /// <summary>Every condition of the actions, nested ones included.</summary>
    public static IEnumerable<EventCondition> Conditions(IReadOnlyList<EventAction> actions) =>
        Actions(actions).SelectMany(a => MapEventActionHandlers.For(a).Conditions(a)).SelectMany(Flatten);

    /// <summary>Every expression of the actions and their conditions, nested ones included.</summary>
    public static IEnumerable<EventExpr> Expressions(IReadOnlyList<EventAction> actions) =>
        Actions(actions).SelectMany(a => MapEventActionHandlers.For(a).Expressions(a))
            .Concat(Conditions(actions).OfType<CompareCondition>().SelectMany(c => new[] { c.Left, c.Right }))
            .SelectMany(Flatten);

    private static IEnumerable<EventCondition> Flatten(EventCondition condition) => condition switch
    {
        AllCondition all => all.Conditions.SelectMany(Flatten).Prepend(condition),
        AnyCondition any => any.Conditions.SelectMany(Flatten).Prepend(condition),
        NotCondition not => Flatten(not.Condition).Prepend(condition),
        _ => [condition],
    };

    private static IEnumerable<EventExpr> Flatten(EventExpr expr) =>
        expr is ArithmeticExpr arithmetic ? Flatten(arithmetic.Left).Concat(Flatten(arithmetic.Right)).Prepend(expr) : [expr];
}
