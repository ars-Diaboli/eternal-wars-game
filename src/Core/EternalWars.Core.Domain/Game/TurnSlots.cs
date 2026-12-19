using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The game's turns as the simultaneous days see them (MP-2, ADR-197, ADR-366): the slots that hold what each turn has open (<see cref="TurnSlot"/>:
/// the one every turn of a day played turn by turn shares, and each person's own on a simultaneous day), the open turns, who ended or began today's
/// turn, whether a conflict stopped or ended the days, and the open turn a command runs in (<see cref="Acting"/>). A part of
/// <see cref="GameState"/> (ADR-451); only <see cref="Turns.SimultaneousDayCoordinator"/> and its watch change it, the rules read it.
/// </summary>
internal sealed class TurnSlots
{
    private readonly SortedDictionary<int, TurnSlot> _own = []; // by player number
    private readonly List<PlayerId> _open = [];

    /// <summary>The slot every turn of a day played turn by turn shares: on a simultaneous day nothing may be open in it.</summary>
    public TurnSlot Shared { get; } = new();

    private Battles.BattleState[] _battles = [];

    // Preserve snapshot semantics for callers retaining a previous list across commands.
    public IReadOnlyList<Battles.BattleState> Battles()
    {
        var count = 0;
        if (!Matches(Shared))
        {
            return Refresh();
        }

        if (_own.Count > 0)
        {
            foreach (var slot in _own.Values)
            {
                if (!Matches(slot))
                {
                    return Refresh();
                }
            }
        }

        return count == _battles.Length ? _battles : Refresh();

        bool Matches(TurnSlot slot) => slot.Battle is not { } battle || (count < _battles.Length && _battles[count++] == battle);

        Battles.BattleState[] Refresh() => _battles = [.. Busy.Select(s => s.Slot.Battle).OfType<Battles.BattleState>()];
    }

    /// <summary>The people whose turns are open at once, in player order (<see cref="GameState.OpenTurns"/>).</summary>
    public IReadOnlyList<PlayerId> Open => _open;

    /// <summary>Whether several people's turns are open at once.</summary>
    public bool IsSimultaneous => _open.Count > 0;

    /// <summary>The players who ended their turn today on a simultaneous day; they do not play again until the next day.</summary>
    public HashSet<PlayerId> DoneToday { get; } = [];

    /// <summary>The players whose turn began today (its income, movement and questions), so a turn begins once a day.</summary>
    public HashSet<PlayerId> BegunToday { get; } = [];

    /// <summary>A conflict had a simultaneous day played again turn by turn: every day after it is too (<see cref="GameState.SimultaneousEnded"/>).</summary>
    public bool Ended { get; set; }

    /// <summary>Why today's simultaneous play must stop, or null (<see cref="GameState.SimultaneousConflict"/>).</summary>
    public string? Conflict { get; set; }

    /// <summary>
    /// The open turn a command or a turn's start runs in on a simultaneous day (<see cref="Act"/>): its battle, question and map events are the
    /// game's while it runs. Null between commands; it outlasts its turn's closing only until the turns go on in order (<see cref="StopActing"/>).
    /// </summary>
    public PlayerId? Acting { get; private set; }

    /// <summary>Until the returned scope is disposed, the game is in <paramref name="player"/>'s open turn; null leaves it where it is.</summary>
    public ActingTurn Act(PlayerId? player)
    {
        if (player is not { } turn)
        {
            return default;
        }

        var before = Acting;
        Acting = turn;
        return new ActingTurn(this, before);
    }

    /// <summary>The acting turn is over before its scope (the turn closed, or the turns go on in order): the game is in the turn it shows.</summary>
    public void StopActing() => Acting = null;

    /// <summary>An acting scope ends: the game is again in the turn it was in before (<paramref name="before"/>).</summary>
    internal void Restore(PlayerId? before) => Acting = before;

    /// <summary>Every slot with something open: the shared one first, then the people's by player number.</summary>
    public IEnumerable<(PlayerId? Player, TurnSlot Slot)> Busy =>
        new[] { ((PlayerId?)null, Shared) }.Concat(_own.Select(s => ((PlayerId?)new PlayerId(s.Key), s.Value))).Where(s => !s.Item2.IsIdle);

    /// <summary>Whether <paramref name="player"/> has a slot of its own (a simultaneous day's person, or one kept from it).</summary>
    public bool HasOwn(PlayerId player) => _own.ContainsKey(player.Value);

    /// <summary><paramref name="player"/>'s own slot while it has one, else the shared one; the shared one for null.</summary>
    public TurnSlot Of(PlayerId? player) => player is { } p && _own.TryGetValue(p.Value, out var own) ? own : Shared;

    /// <summary>The slots <paramref name="viewer"/> looks at first: its own, the shared one, then the others'.</summary>
    public IEnumerable<TurnSlot> For(PlayerId viewer) =>
        (_own.TryGetValue(viewer.Value, out var own) ? [own] : Array.Empty<TurnSlot>())
        .Append(Shared)
        .Concat(_own.Where(s => s.Key != viewer.Value).Select(s => s.Value));

    /// <summary>The question waiting for <paramref name="player"/>'s answer: a battle's while it fights it, else one asked of it; null for none.</summary>
    public PendingDecision? DecisionFor(PlayerId player) => For(player).Select(s => s.DecisionFor(player)).FirstOrDefault(d => d is not null);

    /// <summary>The person whose open turn's slot holds the battle <paramref name="player"/> commands a side of; null when none does.</summary>
    public PlayerId? TurnFighting(PlayerId player) =>
        _own.TryGetValue(player.Value, out var own) && own.Fights(player) ? player
        : _own.Where(s => s.Value.Fights(player)).Select(s => (PlayerId?)new PlayerId(s.Key)).FirstOrDefault();

    /// <summary>
    /// The open turn that is the current player between commands of a simultaneous day unless a view watches another: the LAN host's colour
    /// (<paramref name="host"/>) while its turn is open, else the first open turn.
    /// </summary>
    public PlayerId HostTurn(PlayerId? host) => host is { } h && _open.Contains(h) ? h : _open[0];

    /// <summary>A simultaneous day opened: the turns of <paramref name="people"/> are open, each with a slot of its own.</summary>
    public void OpenTurns(IReadOnlyList<PlayerId> people)
    {
        _open.AddRange(people);
        foreach (var person in people)
        {
            _own.TryAdd(person.Value, new TurnSlot());
        }
    }

    /// <summary><paramref name="player"/>'s turn is no longer open; false when it was not.</summary>
    public bool Close(PlayerId player) => _open.Remove(player);

    /// <summary>No turn is open any more (the day is played turn by turn).</summary>
    public void CloseAll() => _open.Clear();

    /// <summary>The slots with nothing open of the players without an open turn go; the others stay until their battle and question are done.</summary>
    public void CloseIdle()
    {
        foreach (var key in _own.Where(s => s.Value.IsIdle && !_open.Contains(new PlayerId(s.Key))).Select(s => s.Key).ToList())
        {
            _own.Remove(key);
        }
    }

    /// <summary><paramref name="player"/>'s slot goes, with whatever is open in it (a player out of the game).</summary>
    public void Drop(PlayerId player) => _own.Remove(player.Value);
}
