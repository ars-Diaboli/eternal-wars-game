using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Network;

/// <summary>
/// When a LAN game is paused (ADR-195): while a remote colour without a player holds the game up, every command is refused until a player joins
/// that colour or the host lets the computer play it. It tells the seated clients and the host's screen when the pause starts or ends.
/// </summary>
internal sealed class PausePolicy(SeatManager seats)
{
    /// <summary>The pause as the clients were last told it.</summary>
    private KeyedLine? _sent;

    private IReadOnlyList<PausedPlayer> _sentWaiting = [];

    /// <summary>The game was paused or goes on again.</summary>
    public event Action? Changed;

    /// <summary>Set while the host hands a colour to the computer: that command goes through the pause.</summary>
    public bool IsHandingOver { get; private set; }

    /// <summary>
    /// The remote colours that hold the game up, with why: those whose player left, and one nobody has joined whose turn it is or that fights the
    /// battle. Nothing holds up a game not started or over.
    /// </summary>
    public IReadOnlyList<(PlayerId Seat, KeyedLine Reason)> Waiting(GameState state)
    {
        if (!state.IsStarted || state.IsOver)
        {
            return [];
        }

        // Every open battle's: on a simultaneous day each person may fight one (ADR-366).
        var sides = state.OpenBattles.SelectMany(b => new[] { b.Attacker, b.Defender }).Where(p => !p.IsComputer).Select(p => p.Owner).ToList();
        var waiting = new List<(PlayerId, KeyedLine)>();
        foreach (var seat in seats.RemoteSeats.Where(s => seats.PlayerAt(s) is null && !state.GetPlayer(s).IsDefeated))
        {
            if (seats.LeftReason(seat) is { } left)
            {
                waiting.Add((seat, left));
            }
            else if (state.CurrentPlayer.Id == seat || sides.Contains(seat))
            {
                waiting.Add((seat, KeyedLine.Of("lan.pause.nobody", ("player", state.GetPlayer(seat).Name))));
            }
        }

        return waiting;
    }

    /// <summary>Why the game is paused, as the players see it; null while it goes on.</summary>
    public KeyedLine? Reason(GameState state) => Reason(Waiting(state), state);

    private static KeyedLine? Reason(IReadOnlyList<(PlayerId Seat, KeyedLine Reason)> waiting, GameState state) => waiting is { Count: > 0 }
        ? KeyedLine.Of("lan.pause.reason",
            ("reasons", waiting.Select(w => w.Reason).Aggregate((all, next) => KeyedLine.Of("common.two-sentences", ("first", all), ("second", next)))),
            ("players", Names(waiting, state)))
        : null;

    /// <summary>The names one by one, for every computer to show them in its own language.</summary>
    private static KeyedLine Names(IEnumerable<(PlayerId Seat, KeyedLine Reason)> waiting, GameState state) =>
        waiting.Select(w => KeyedLine.Written(state.GetPlayer(w.Seat).Name)).Aggregate((all, next) => KeyedLine.Of("common.listed", ("first", all), ("second", next)));

    /// <summary>The refusal of every command while the game is paused; null while it goes on.</summary>
    public CommandResult? Refusal(GameState state) => Waiting(state) is { Count: > 0 } waiting
        ? CommandResult.Rejected(KeyedLine.Of("refusal.lan.paused-for", ("players", Names(waiting, state))))
        : null;

    /// <summary>Runs the host's command that lets the computer play a colour, through the pause (<see cref="IsHandingOver"/>).</summary>
    public CommandResult HandOver(Func<CommandResult> run)
    {
        IsHandingOver = true;
        try
        {
            return run();
        }
        finally
        {
            IsHandingOver = false;
        }
    }

    /// <summary>Tells a client that has just got the game that it is paused, if it is; the next <see cref="Send"/> tells it when the join ends it.</summary>
    public void TellJoined(HostPeer peer)
    {
        if (_sent is { } paused)
        {
            peer.Connection.Send(new GamePaused(paused) { Waiting = _sentWaiting });
        }
    }

    /// <summary>Tells the seated clients, and the host's screen, when the game is paused or goes on again since they were last told.</summary>
    public void Send(GameState state)
    {
        var waiting = Waiting(state);
        var reason = Reason(waiting, state);
        var details = waiting.Select(w => new PausedPlayer(w.Seat, state.GetPlayer(w.Seat).Name, w.Reason)).ToArray();
        if (reason == _sent && details.SequenceEqual(_sentWaiting))
        {
            return;
        }

        (_sent, _sentWaiting) = (reason, details);
        foreach (var peer in seats.Seated)
        {
            peer.Connection.Send(new GamePaused(reason) { Waiting = details });
        }

        Changed?.Invoke();
    }
}
