using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Turns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Composition root of a running game: one state, one bus, the services that mutate the state.
/// Front-ends (3D game, 2D harness, tests, AI, simulator) change the game exclusively through
/// <see cref="Execute"/> and observe it exclusively through <see cref="Events"/>. Every accepted command is
/// recorded in <see cref="CommandLog"/>; seed + map + log reproduce the game exactly (ADR-036).
/// </summary>
public sealed class GameSession
{
    private readonly List<GameCommand> _log = [];
    private readonly CommandHandlers _handlers = new();
    private long _published;
    private bool _startingOrStarted;
    private bool _dispatching;
    private readonly EventBus _outside = new(); // Events: everyone outside the rules
    private readonly ViewFailures _viewFailures = new(); // what they throw while a command runs, handed on once it is done (ADR-524)
    private int _unheard;
    private readonly ViewSink? _viewSink;
    private readonly VisibilityService _visibility;
    private readonly PlayTestService _playTest;

    /// <summary>The runtime switch that turns on <see cref="CheckRefusals"/> (ADR-239).</summary>
    internal const string CheckRefusalsSwitch = "EternalWars.CheckRefusals";

    /// <summary>
    /// Checks that a refused command left the game as it was (its digest text unchanged) and fails loudly otherwise; it costs a digest a command.
    /// On when the process starts with the runtime switch <see cref="CheckRefusalsSwitch"/>, as the test project does (ADR-239); read once, so
    /// nothing turns it on or off while games run.
    /// </summary>
    internal static bool CheckRefusals { get; } = AppContext.TryGetSwitch(CheckRefusalsSwitch, out var on) && on;

    public int RecordDigestVersion => State.TravelVersion;

    public static GameSession FromRecord(GameState state, int digestVersion)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.IsStarted)
        {
            throw new InvalidOperationException("A record needs an unstarted map.");
        }

        state.TravelVersion = Math.Max(GameStateDigest.FifthVersion, digestVersion);
        if (state.TravelVersion <= GameStateDigest.EighthVersion)
        {
            foreach (var dwelling in state.ObjectsOf<CreatureDwelling>())
            {
                dwelling.RestoreRecordedLayout(state);
            }
        }

        return new GameSession(state);
    }

    public GameSession(GameState state, IEventBus? bus = null)
        : this(state, bus, followsHost: false)
    {
    }

    private GameSession(GameState state, IEventBus? bus, bool followsHost)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
        Queries = new SessionQueries(this);
        RoutePlans = new HeroRoutePlans(this);
        _outside.Subscribe<MapObjectVisited>(RoutePlans.Visited);
        Bus = bus ?? new EventBus();
        FollowsHost = followsHost;
        if (followsHost)
        {
            State.Map.Freeze();
        }

        State.DisplayTurn = () => Watched;
        _viewSink = followsHost ? new ViewSink(State) : null;
        Bus.Subscribe<Core.Events.IEvent>(_ => _published++);

        // Core handlers subscribe first so their follow-up events are queued before views react. A LAN client's session runs no rules, so
        // nothing of the rules listens to the events its host sends (nor reveals anything: its fog is the host's).
        var visibility = new VisibilityService(State, Bus);
        _visibility = visibility;
        if (!followsHost)
        {
            visibility.SubscribeTo(Bus);
        }

        Flow = new GameFlowService(State, Bus);
        Economy = new EconomyService(State, Bus);
        Armies = new ArmyService(State, Bus);
        Progression = new ProgressionService(State, Bus);
        Artifacts = new ArtifactService(State, Bus);
        var objects = new ObjectInteractionContext(State, Bus, Economy, visibility);
        var townVisits = new TownVisitService(State, Bus, Progression, Artifacts);
        var boxes = new PandorasBoxService(objects, Progression, Artifacts);
        var recruits = new HeroRecruitment(State, Progression);
        Battles = new BattleService(State, Bus, Armies, Progression, Artifacts, Economy, townVisits, boxes);
        Guards = new GuardService(State, Bus, Battles);
        Towns = new TownService(State, Bus, Economy, townVisits, recruits);
        TownArmies = new TownArmyService(State, Bus, Economy);
        TownCalendar = new TownCalendar(State, Bus, townVisits);
        Caravans = new CaravanService(State, Bus, Economy);
        Grail = new GrailService(objects, Artifacts);
        MapEvents = new MapEventService(objects, Progression, Artifacts, Battles, townVisits, recruits);
        Interactions = new MapObjectInteractionService(objects, Battles, Guards, Progression, Artifacts, Grail, townVisits, recruits, MapEvents);
        ObjectDecisions = new ObjectDecisionService(objects, Battles, Progression, Artifacts, townVisits, boxes);
        ObjectShops = new ObjectShopService(objects, Progression, Artifacts, recruits);
        ObjectLifecycle = new ObjectLifecycleService(objects, Artifacts);
        if (!followsHost)
        {
            MapEvents.SubscribeTo(Bus);
        }

        Movement = new HeroMovementService(State, Bus, Interactions, MapEvents, () => ChangeStamp);
        AdventureMagic = new Magic.AdventureMagicService(State, Bus, visibility, townVisits);
        if (!followsHost)
        {
            AdventureMagic.SubscribeTo(Bus);
        }

        DecidingBattles = new DecidingBattleService(State, Bus, Battles);

        // The list's order is the rules' order at every step of the calendar (ITurnPhaseParticipant): it fixes the events and the random draws.
        Days = new SimultaneousDayCoordinator(State, Bus);
        if (!followsHost)
        {
            Days.SubscribeTo(Bus);
        }

        CalendarOrder = [MapEvents, Progression, Movement, new ManaRestoration(State, Bus), TownCalendar, Caravans, Economy, Guards, ObjectLifecycle];
        Turns = new TurnService(State, Bus, DecidingBattles, Days, CalendarOrder);

        AdventureCommandHandlers.Register(_handlers, Movement, Turns, Guards, Progression, Armies, AdventureMagic, Grail, new HeroDismissalService(State, Bus));
        ObjectCommandHandlers.Register(_handlers, ObjectDecisions, ObjectShops, MapEvents);
        TownCommandHandlers.Register(_handlers, Towns, TownArmies, Caravans, Economy);
        ArtifactCommandHandlers.Register(_handlers, Artifacts, Armies);
        BattleCommandHandlers.Register(_handlers, Battles);
        _handlers.Add<HandToComputerCommand>(c =>
        {
            Flow.HandToComputer(c.Player);
            Battles.HandToComputer(c.Player);
            Turns.LeaveOpenTurns(c.Player); // on a simultaneous day the computer plays its turn after the people (ADR-197)
        });
        _handlers.Add<HandToPersonCommand>(c => Flow.HandToPerson(c.Player));
        _handlers.Add<PlayTurnByTurnCommand>(c => Turns.PlayTurnByTurn(c.Reason));
        _playTest = new PlayTestService(State, Bus, visibility, Economy, Progression);
        _handlers.Add<CheatResourcesCommand>(_playTest.Resources);
        _handlers.Add<CheatLevelsCommand>(_playTest.Levels);
        _handlers.Add<CheatCreaturesCommand>(_playTest.Creatures);

        // The chronicle (ADR-490) only adds up what the rules did, after them; on a LAN client only what its host sent (what it may see, ADR-490).
        new ChronicleService(State).SubscribeTo(Bus);

        // Everyone outside the rules (views, tools, a LAN host) hears the rules' events after the rules have, on a bus of their own, so they can be
        // left out while the game is moved on unheard (Unheard, ADR-234). Last, so each event reaches them after every rule, as before. What they
        // throw while a command runs never reaches the rules (ADR-524).
        Bus.Subscribe<Core.Events.IEvent>(e =>
        {
            if (_unheard == 0)
            {
                _dispatching = true;
                try { _viewFailures.Publish(_outside, e); }
                finally { _dispatching = false; }
            }
        });
    }

    /// <summary>
    /// Where today's commands begin in <see cref="CommandLog"/> on a simultaneous day (MP-2, ADR-197): the commands before it rebuild the game as
    /// the day opened, which a LAN host plays again turn by turn after a conflict. 0 before the first simultaneous day.
    /// </summary>
    public int SimultaneousDayStart => Days.DayStart;

    /// <summary>The simultaneous days: open turns, whose turn a command runs in, the conflict watch (ADR-217).</summary>
    private SimultaneousDayCoordinator Days { get; }

    /// <summary>
    /// Whether the battle and question the state holds now (<see cref="GameState.Battle"/>, <see cref="GameState.PendingDecision"/>) are those it
    /// shows between commands (ADR-366): always but on a simultaneous day while a command of another open turn runs, whose battle and question are
    /// that person's. Views leave the battle and question events of such a command alone; the map's events are everyone's.
    /// </summary>
    public bool InShownTurn => Days.InShownTurn;

    /// <summary>
    /// On a simultaneous day, the open turn whose battle and question the state shows between commands (ADR-366): null, the default, is the LAN
    /// host's colour (<see cref="GameOptions.HostPlayer"/>), else the first open turn. The replay viewer follows the battle it shows. It changes no
    /// rule: every command runs in its own player's turn.
    /// </summary>
    public Common.PlayerId? Watched { get; private set; }

    /// <inheritdoc cref="Watched"/>
    public void Watch(Common.PlayerId? player) => Watched = player;

    public GameState State { get; }

    public SessionQueries Queries { get; }

    /// <summary>Map input saved separately from commands and simulation state (ADR-772).</summary>
    public HeroRoutePlans RoutePlans { get; }

    /// <summary>Battle AI levels for simulator comparisons.</summary>
    public (BattleAiLevel Attacker, BattleAiLevel Defender) BattleAiLevels
    {
        get => Battles.AiLevels;
        set => Battles.AiLevels = value;
    }

    /// <summary>
    /// A LAN client's session (ADR-193, <see cref="FollowingHost"/>): its state is the player's view, which the host keeps up to date and whose
    /// events it publishes on <paramref name="bus"/>; the rules never run here, so every command must go to the host (<see cref="Route"/>).
    /// </summary>
    public static GameSession FollowingHost(GameState state, IEventBus bus, int travelVersion = GameStateDigest.CurrentVersion)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfLessThan(travelVersion, GameStateDigest.FifthVersion);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(travelVersion, GameStateDigest.CurrentVersion);
        state.TravelVersion = travelVersion;
        return new(state, bus, followsHost: true);
    }

    /// <summary>
    /// Where a LAN client puts what the host sent (ADR-218): only a session that follows the host has one (<see cref="FollowingHost"/>); null
    /// otherwise.
    /// </summary>
    public IViewSink? ViewSink => _viewSink;

    /// <summary>Whether this is a LAN client's session (<see cref="FollowingHost"/>): it runs no rules.</summary>
    public bool FollowsHost { get; }

    /// <summary>The game's events, for everyone outside the rules: views, tools, a LAN host. The rules hear them first.</summary>
    public IEventSubscriber Events => _outside;

    /// <summary>
    /// Until the returned scope is disposed, the game's events reach only the rules, not <see cref="Events"/>' subscribers: the replay viewer moves
    /// its game on by many commands at once without its views reacting to each, then builds them again on the state (ADR-234). Nests.
    /// </summary>
    public IDisposable Unheard()
    {
        _unheard++;
        return new UnheardScope(this);
    }

    /// <summary>
    /// Where a command goes once it is authorized, before it runs (ADR-192): null runs every command here. A LAN host refuses the commands of a
    /// player who plays on another computer; a LAN client sends its own player's commands to the host and runs only what the host sends back.
    /// </summary>
    public ICommandRoute? Route { get; set; }

    /// <summary>Accepted commands in order. Together with the map and <see cref="GameOptions.Seed"/> this replays the game.</summary>
    public IReadOnlyList<GameCommand> CommandLog => _log;

    /// <summary>
    /// A number that grows whenever the game may have changed: a command accepted, an event published, one of its heroes moved, or, on a LAN client, the
    /// host's view written in (ADR-236). While it stays the same, what was worked out from the state still holds (route caches).
    /// </summary>
    internal long ChangeStamp => _log.Count + _published + State.HeroMoves.Count + (_viewSink?.Writes ?? 0);

    /// <summary>Queries: daily income.</summary>
    internal EconomyService Economy { get; }

    /// <summary>Queries: route planning (<see cref="HeroMovementService.FindPath"/>).</summary>
    internal HeroMovementService Movement { get; }

    /// <summary>Queries: who commands a battle side.</summary>
    internal BattleService Battles { get; }

    /// <summary>Queries: army power (dispositions).</summary>
    internal GuardService Guards { get; }

    /// <summary>The map events (ADR-115); <see cref="MapEventService.IsBusy"/> tells whether one is running.</summary>
    internal MapEventService MapEvents { get; }

    /// <summary>The command types that have a handler: every concrete <see cref="GameCommand"/>.</summary>
    internal IReadOnlyCollection<Type> HandledCommandTypes => _handlers.CommandTypes;

    internal GameFlowService Flow { get; }

    internal ArmyService Armies { get; }

    internal ArtifactService Artifacts { get; }

    internal ProgressionService Progression { get; }

    internal MapObjectInteractionService Interactions { get; }

    internal ObjectDecisionService ObjectDecisions { get; }

    internal ObjectShopService ObjectShops { get; }

    internal ObjectLifecycleService ObjectLifecycle { get; }

    internal GrailService Grail { get; }

    internal IReadOnlyList<ITurnPhaseParticipant> CalendarOrder { get; }

    internal TurnService Turns { get; }

    internal DecidingBattleService DecidingBattles { get; }

    internal TownService Towns { get; }

    internal TownArmyService TownArmies { get; }

    internal TownCalendar TownCalendar { get; }

    internal CaravanService Caravans { get; }

    private Magic.AdventureMagicService AdventureMagic { get; }

    private IEventBus Bus { get; }

    private sealed class UnheardScope(GameSession session) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                session._unheard--;
            }
        }
    }

    /// <summary>
    /// Starts the game: day 1 (a play-test's day, ADR-267), the first player's turn. Part of every game, so it is not a command. A tournament that
    /// <see cref="TournamentRules.WhyNot"/> refuses does not start. What a view throws meanwhile is thrown once the game has started (ADR-524).
    /// </summary>
    public void Start()
    {
        using var views = _viewFailures.Hold();
        if (TournamentRules.WhyNot(State) is { } notATournament)
        {
            throw new InvalidOperationException(notATournament.Text); // the new-game screen asks first (ADR-366)
        }

        if (_startingOrStarted || State.IsStarted)
        {
            throw new InvalidOperationException("The game has already started.");
        }

        _startingOrStarted = true;
        State.Map.Freeze();
        new Campaigns.CarriedHeroService(State, Bus).Place(); // before the placeholders: a carried hero takes one of its person's (ADR-241)
        new PlaceholderService(State, Bus).Resolve();
        Grail.Bury();
        Flow.RemoveSurplusHeroes();
        _playTest.PrepareStart(); // a play-test's day and start tile (ADR-267)
        Flow.Begin();
        Artifacts.RollUnsetPickups();
        ObjectLifecycle.PreparePrisons();
        ObjectLifecycle.PrepareObjects();
        TownCalendar.DrawGuilds();
        Turns.StartGame();
        _playTest.RevealOnStart();
        Settle();
        Days.Started(_log.Count);
        views.Rethrow();
    }

    /// <summary>
    /// Validates and applies a command. Refused commands change nothing and are not logged; game-rule outcomes
    /// that are not refusals (a step into a wall) come back in <see cref="CommandResult.Outcome"/>. What a subscriber of <see cref="Events"/>
    /// throws meanwhile is thrown once the command is logged and the game settled (ADR-524): one failure as itself, several as one
    /// <see cref="AggregateException"/>; the command is done all the same.
    /// </summary>
    public CommandResult Execute(GameCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (_viewFailures.Holding || _dispatching)
        {
            return CommandResult.Rejected(KeyedLine.Of("refusal.session.busy"));
        }

        using var views = _viewFailures.Hold();
        var result = Run(command switch
        {
            ChooseEventArmyCommand c => c with { Keep = Array.AsReadOnly(c.Keep.ToArray()) },
            TransformCreaturesCommand c => c with { Orders = Array.AsReadOnly(c.Orders.ToArray()) },
            RecruitManyCommand c => c with { Orders = Array.AsReadOnly(c.Orders.ToArray()) },
            _ => command,
        });
        views.Rethrow();
        return result;
    }

    private CommandResult Run(GameCommand command)
    {
        if (!State.IsStarted)
        {
            return CommandResult.Rejected(KeyedLine.Of("refusal.session.not-started"));
        }

        if (State.IsOver)
        {
            return CommandResult.Rejected(KeyedLine.Of("refusal.session.over"));
        }

        // A simultaneous day's conflict stops the day until the host plays it again turn by turn (ADR-197).
        if (Days.Stopped(command) is { } stopped)
        {
            return CommandResult.Rejected(stopped);
        }

        if (Authorize(command) is { } refusal)
        {
            return CommandResult.Rejected(refusal);
        }

        // A play-test's cheats are for one computer: a LAN game refuses them (ADR-267).
        if (Route is not null && command is CheatResourcesCommand or CheatLevelsCommand or CheatCreaturesCommand)
        {
            return CommandResult.Rejected(KeyedLine.Of("refusal.session.lan-cheats"));
        }

        if (Route?.Route(command) is { } routed)
        {
            return routed;
        }

        if (FollowsHost)
        {
            return CommandResult.Rejected(KeyedLine.Of("refusal.session.follows-host"));
        }

        object? outcome;

        // On a simultaneous day a command runs in its player's turn (ADR-197, ADR-451); between commands the game is in the turn it shows.
        using (Days.TurnOf(command))
        {
            var published = _published;
            var before = CheckRefusals ? GameStateDigest.DescribeForRefusal(State) : null;
            try
            {
                // Handlers validate before they mutate, so a refusal leaves the state untouched. Only a rule's refusal is caught: any other
                // exception is a bug and goes on up. A view's exception never gets here (ADR-524), so its refusal is not taken for the rules'.
                outcome = _handlers.Handle(command);
            }
            catch (CommandRefusedException e)
            {
                if (published != _published || before is not null && GameStateDigest.DescribeForRefusal(State) != before)
                {
                    throw new InvalidOperationException($"{command} was refused ({e.Message}) after it had changed the game.", e);
                }

                return CommandResult.Rejected(e.Reason) with { ChangesNothing = e.ChangesNothing };
            }

            _log.Add(command);

            // A map event waiting for an answer, a battle or a level-up goes on once nothing is pending.
            using var settlement = Days.SettlementTurn();
            MapEvents.Pump();
            Settle();
        }

        Days.Executed(_log.Count);
        var onward = command is MoveHeroCommand { StopAfter: not null }
            && outcome is MovementOutcome { StepsTaken: > 0, StopReason: MoveResult.Moved, Arrived: false };
        Bus.Publish(new CommandExecuted(command, onward));
        return CommandResult.Accepted(outcome);
    }

    /// <summary>
    /// Checks who is out and whether the game is won (ADR-057). A player defeated in its own turn passes it on, which
    /// may start a new day and decide more.
    /// </summary>
    private void Settle()
    {
        foreach (var gone in State.OpenTurns.Where(p => State.GetPlayer(p).IsDefeated).ToList())
        {
            Turns.LeaveOpenTurns(gone); // out of the game on a simultaneous day
        }

        for (var i = 0; i < State.Players.Count + 1; i++)
        {
            Flow.Evaluate();
            if (State.IsOver || !State.CurrentPlayer.IsDefeated || State.PendingDecision is not null || State.Battle is not null)
            {
                return;
            }

            Turns.EndTurn();
        }
    }

    /// <summary>
    /// The commands taken for any colour at any time, also out of its turn: a player setting, changed whenever the player likes; the computer
    /// taking a player over and a simultaneous day played again turn by turn, whenever the LAN host decides (ADR-195, ADR-197). A LAN host takes
    /// only some of them from a client (ADR-525).
    /// </summary>
    internal static readonly IReadOnlySet<Type> AnyTimeCommands = new HashSet<Type>
    {
        typeof(SetAutoCombatCommand), typeof(HandToComputerCommand), typeof(PlayTurnByTurnCommand),
    };

    /// <summary>
    /// Who may give the command now: a battle command (<see cref="IBattleCommand"/>) whoever's turn it is while a battle is fought, the auto combat
    /// setting and the computer taking a player over at any time, everything else in the player's own turn; a hero command (<see cref="IHeroCommand"/>) only for an own hero on the map.
    /// </summary>
    private KeyedLine? Authorize(GameCommand command)
    {
        if (!State.HasPlayer(command.Player))
        {
            return KeyedLine.Of("refusal.unknown-player", ("player", command.Player.Value + 1));
        }

        // In battle each side is commanded by its own player, whoever's turn it is on the map; on a simultaneous day in the battle of its own (ADR-366).
        if (command is IBattleCommand)
        {
            return Days.BattleRefusal(command.Player);
        }

        if (AnyTimeCommands.Contains(command.GetType()))
        {
            return null;
        }

        // Its own turn; on a simultaneous day each turn with its own battle and question, so nobody waits for another's (ADR-366).
        if (Days.Refusal(command.Player) is { } notNow)
        {
            return notNow;
        }

        if (command is IHeroCommand { Hero: var hero })
        {
            if (State.MapHero(hero) is null)
            {
                return KeyedLine.Of("refusal.unknown-hero", ("hero", hero.Value));
            }

            if (State.GetHero(hero).Owner != command.Player)
            {
                return KeyedLine.Of("refusal.hero-not-owned", ("hero", hero), ("player", command.Player));
            }
        }

        // The stack's receiver must be on the map too; whether the two may trade is the army's rule.
        if (command is MoveStackCommand { ToHero: var to } && State.MapHero(to) is null)
        {
            return KeyedLine.Of("refusal.unknown-hero", ("hero", to.Value));
        }

        return null;
    }
}
