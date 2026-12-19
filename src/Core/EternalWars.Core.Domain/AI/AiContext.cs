using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// What the parts of the <see cref="AdventureAi"/> share: the game, the weights, the battle estimator, the commands issued, and the turn's
/// main hero and claimed targets. It also holds the AI's measures: army power (Σ count × creature value, the measure the neutral guards use
/// too), armies as the player knows them (ADR-125) and resources in gold.
/// </summary>
internal sealed class AiContext(GameSession session, AiWeights weights, bool controlHumanSlots)
{
    private readonly List<string> _refusals = [];
    private readonly List<KnownObject> _guardsAround = []; // GuardsToBeat's, reused

    public GameSession Session => session;

    public GameState State { get; } = session.State;

    public AiWeights Weights => weights;

    /// <summary>Whether the AI also plays human slots and the battle sides of human players (the simulator).</summary>
    public bool ControlHumanSlots => controlHumanSlots;

    public BattleEstimator Estimator { get; } = new(session.State);

    /// <summary>The player's main hero this turn: the strongest army; the others carry troops to it.</summary>
    public HeroId? Main { get; set; }

    /// <summary>The targets a hero of the player already heads for this turn.</summary>
    public HashSet<MapPosition> Claimed { get; } = [];

    /// <summary>
    /// The gold each town of the player keeps back for what it saves for, as its last run worked it out (<see cref="TownManager"/>): creatures
    /// that gold would buy are not bought, so they do not call a hero home (ADR-475).
    /// </summary>
    public Dictionary<MapObjectId, int> TownReserves { get; } = [];

    /// <summary>Commands the AI issued, and how many of them the game refused (should stay 0).</summary>
    public int Commands { get; private set; }

    public int Refused { get; private set; }

    /// <summary>The refused commands with the game's reasons.</summary>
    public IReadOnlyList<string> Refusals => _refusals;

    /// <summary>
    /// Whether there is no tomorrow before the deciding battle, so everything goes into the army that fights it: an arena map's preparation day
    /// (ADR-160) or a tournament's last building day (ADR-366).
    /// </summary>
    public bool Preparing => ArenaRules.IsPreparationDay(State) || DaysLeft == 1;

    /// <summary>
    /// The building days a tournament has left, today included (ADR-366): 1 on its last day, 0 on the battle's; null on any other map.
    /// </summary>
    public int? DaysLeft => State.Rules.Tournament ? Math.Max(0, TournamentRules.BattleDay(State.Options) - State.Date.AbsoluteDay) : null;

    /// <summary>
    /// Whether the deciding battle is so near that the hero risks only small losses (<see cref="AiWeights.ArenaLoss"/>): the preparation day, or a
    /// tournament's last <see cref="AiWeights.CarefulDays"/> days, when a fallen hero's army could not be rebuilt (ADR-366).
    /// </summary>
    public bool Careful => Preparing || DaysLeft <= weights.CarefulDays;

    /// <summary>
    /// Whether the towns spend everything on the army that fights the deciding battle (<see cref="TownManager.PrepareTown"/>): on the
    /// preparation day, and in a tournament's last <see cref="AiWeights.ArmingDays"/> days once no week begins before its battle, so no growth is
    /// left to build for (ADR-366).
    /// </summary>
    public bool Arming => Preparing || (DaysLeft > 0 && DaysLeft <= weights.ArmingDays && WeeksToCome == 0);

    /// <summary>The days after today whose income still comes before a tournament's battle; unlimited on any other map.</summary>
    public int IncomeDays => DaysLeft is { } left ? Math.Max(0, left - 1) : int.MaxValue;

    /// <summary>The weeks that still begin before a tournament's battle, after today (each brings the towns' and dwellings' growth); unlimited on any other map.</summary>
    public int WeeksToCome => DaysLeft is { } left
        ? Enumerable.Range(State.Date.AbsoluteDay + 1, Math.Max(0, left - 1)).Count(day => (day - 1) % GameDate.DaysPerWeek == 0)
        : int.MaxValue;

    /// <summary>
    /// Whether <paramref name="position"/> is ground the player has yet to explore: on the map, unexplored, and not in the other player's
    /// tournament zone, which it never sees (<see cref="TournamentRules.Reaches"/>).
    /// </summary>
    public bool Unknown(PlayerId owner, MapPosition position) =>
        State.Map.Contains(position) && !State.Fog.IsExplored(owner, position) && TournamentRules.Reaches(State, owner, position);

    /// <summary>Whether the player is still the one to move and the game goes on.</summary>
    public bool Active(PlayerId player) => !State.IsOver && State.CurrentPlayer.Id == player;

    /// <summary>Runs a command through the session (ADR-036) and counts it, and its refusal.</summary>
    public CommandResult Execute(GameCommand command)
    {
        var result = session.Execute(command);
        Commands++;
        if (!result.IsAccepted)
        {
            Refused++;
            _refusals.Add($"day {State.Date.AbsoluteDay}: {command}: {result.Error}");
        }

        return result;
    }

    public long Power(CreatureStack stack) => (long)stack.Count * State.Creatures.Get(stack.Creature).FightValue;

    /// <summary>The army's power: <see cref="Power"/> summed over its stacks, slot by slot (a loop: every candidate target asks it).</summary>
    public long ArmyPower(Army army)
    {
        long power = 0;
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            if (army[slot] is { } stack)
            {
                power = checked(power + Power(stack));
            }
        }

        return power;
    }

    /// <summary>
    /// What the player knows of armies it does not own (ADR-125): the counts its heroes' Scouting shows, the middle of each amount's range for
    /// the rest. <paramref name="owner"/>: the army's owner, null for neutral.
    /// </summary>
    public Army Seen(IEnumerable<CreatureStack> stacks, MapPosition at, PlayerId? owner) =>
        AdventureIntel.Reckoned(AdventureIntel.ScoutStacks(State, stacks, at, owner, State.CurrentPlayer.Id));

    public Army Seen(Hero enemy) => AdventureIntel.Reckoned(AdventureIntel.ScoutHero(State, enemy, State.CurrentPlayer.Id).Stacks);

    /// <summary>A monster as the player reckons it (<see cref="Seen(IEnumerable{CreatureStack}, MapPosition, PlayerId?)"/>) at the count it remembers (<see cref="RememberedCount"/>).</summary>
    public CreatureStack SeenMonster(MonsterGuard monster) =>
        Seen([new CreatureStack(monster.Creature, RememberedCount(monster))], monster.Position, null)[0]!;

    /// <summary>
    /// A monster's count as the player knows it (ADR-549): in sight the live one, out of sight the one it was last noticed with
    /// (<see cref="ObjectMemory.Recollection.SightingOf"/>), though it may have fought since; out of sight with no sighting (a memory
    /// filled from a host's description) 1, never the live count.
    /// </summary>
    private int RememberedCount(MonsterGuard monster) =>
        State.Fog.IsInSight(State.CurrentPlayer.Id, monster.Position)
            ? Math.Max(1, monster.Count ?? 1)
            : State.Memory.Recall(State.CurrentPlayer.Id).SightingOf(monster.Id)?.Count ?? 1;

    /// <summary>
    /// The stacks a hero entering <paramref name="position"/> must beat, as its player remembers the monsters around it (ADR-549): those on the
    /// eight tiles around (a pickup only those guarding in Area mode, ADR-065), lowest id first, each as the player reckons it
    /// (<see cref="Seen(IEnumerable{CreatureStack}, MapPosition, PlayerId?)"/>). A monster in sight counts as it is; one out of sight as it
    /// was last noticed, even when it has been beaten since; one never seen guards nothing. In sight the memory is the live map, so there the
    /// stacks are the live map's. None (an empty array, no allocation) on a tile no remembered monster guards.
    /// </summary>
    public CreatureStack[] GuardsToBeat(MapPosition position, bool pickup)
    {
        var player = State.CurrentPlayer.Id;
        var memory = State.Memory.Recall(player);
        if (!State.Map.Contains(position) || !memory.IsGuarded(position))
        {
            return [];
        }

        var around = _guardsAround;
        around.Clear();
        foreach (var direction in DirectionExtensions.All)
        {
            if (memory.CellAt(position.Step(direction)) is ({ Definition.Kind: MapObjectKind.Monster } known, _) && !around.Contains(known))
            {
                around.Add(known);
            }
        }

        around.Sort(static (a, b) => a.Id.Value.CompareTo(b.Id.Value));
        List<CreatureStack>? stacks = null;
        foreach (var known in around)
        {
            if (Remembered(memory, known, pickup) is { } stack)
            {
                (stacks ??= []).Add(stack);
            }
        }

        around.Clear();
        return stacks is null ? [] : [.. stacks];
    }

    /// <summary>
    /// A remembered monster as the player reckons it: in sight as it is, out of sight with the count and mode it was last noticed with (1 and
    /// Classic should the memory have none, a memory filled from a host's description: nothing live is read out of sight); null when it guards
    /// no pickup and one is asked.
    /// </summary>
    private CreatureStack? Remembered(ObjectMemory.Recollection memory, KnownObject known, bool pickup)
    {
        var live = State.FindObject(known.Id) as MonsterGuard;
        var inSight = live is not null && State.Fog.IsInSight(State.CurrentPlayer.Id, live.Position);
        var (count, mode) = inSight
            ? (Math.Max(1, live!.Count ?? 1), live.Mode)
            : memory.SightingOf(known.Id) is { } sighting ? (sighting.Count, sighting.Mode)
            : (1, GuardMode.Classic);
        return (known.Look.Creature ?? (inSight ? live!.Creature : (CreatureId?)null)) is not { } creature || (pickup && mode != GuardMode.Area)
            ? null
            : Seen([new CreatureStack(creature, count)], known.Position, null)[0];
    }

    /// <summary>What may be spent at a map object: the resources less the part of the gold kept back (<see cref="AiWeights.KeptGoldPart"/>).</summary>
    public ResourceSet Spare(PlayerId player)
    {
        var resources = State.GetPlayer(player).Resources;
        return resources - new ResourceSet(Gold: resources.Gold / Math.Max(1, weights.KeptGoldPart));
    }

    public bool OwnTeam(PlayerId player, PlayerId? other) => other is { } o && (o == player || State.AreAllies(o, player));

    /// <summary>Resources in gold (<see cref="GoldValue"/>).</summary>
    public static double Value(ResourceSet resources)
    {
        double value = 0;
        foreach (var resource in ResourceTypes)
        {
            value += GoldValue(resource, resources[resource]);
        }

        return value;
    }

    private static readonly ResourceType[] ResourceTypes = Enum.GetValues<ResourceType>();

    /// <summary>An amount of a resource in gold: lumber and ore 125 each, the magic resources 500.</summary>
    public static double GoldValue(ResourceType resource, int amount) => amount * resource switch
    {
        ResourceType.Gold => 1,
        ResourceType.Lumber or ResourceType.Ore => 125,
        _ => 500,
    };
}
