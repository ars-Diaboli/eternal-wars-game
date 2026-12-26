using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Network;

/// <summary>
/// The host's lobby (ADR-194): players join before the game exists, take an open colour and write in the chat while the host sets the game up
/// (<see cref="SetGame"/>: the map, its settings, how each colour is played). <see cref="StartGame"/> hands the seated clients to a
/// <see cref="GameHost"/> for the game built from that setup.
/// </summary>
/// <remarks>
/// A client that joins takes the first open colour, or waits without one when none is open; a colour the host takes back (to play it here or by
/// the computer) leaves its player waiting, who takes the next open colour there is. At most <see cref="NetLimits.MaxWaitingForColour"/> wait
/// so; one more joining is turned away. Everything happens on the caller's thread in <see cref="Poll"/>.
/// </remarks>
/// <param name="hostName">The host's player.</param>
/// <param name="content">The tables the game will be built from: a client that plays with others is turned away (ADR-780).</param>
public sealed class LobbyHost(string hostName, ContentCatalogs content) : IDisposable
{
    private readonly List<Peer> _peers = [];
    private KeyedLine _game = KeyedLine.Written("");
    private IReadOnlyList<KeyedLine> _settings = [];
    private IReadOnlyList<LobbySeat> _seats = [];
    private long _revision;
    private bool _done;
    private bool _resend;

    /// <summary>A player joined or left, the setup or seats changed, or a joined player changed readiness.</summary>
    public event Action? Changed;

    /// <summary>A line of the chat (who wrote it, empty for the lobby's own lines; the text), the host's own included.</summary>
    public event Action<string, string>? ChatReceived;

    /// <summary>The host's player.</summary>
    public string HostName { get; } = hostName;

    /// <summary>The lobby as the clients see it.</summary>
    public LobbyState Lobby => new(
        HostName,
        _game,
        _settings,
        [.. _seats.Select(s => s.Kind == SeatKind.Remote ? s with { Player = PlayerAt(s.Id), Ready = IsReadyAt(s.Id) } : s)],
        [.. Joined.Where(p => p.Seat is null).Select(p => p.Name!)]);

    /// <summary>The name of the client in <paramref name="seat"/>; null while nobody has taken it.</summary>
    public string? PlayerAt(PlayerId seat) => Joined.FirstOrDefault(p => p.Seat == seat)?.Name;

    /// <summary>Whether the joined player of <paramref name="seat"/> is ready for the current setup.</summary>
    public bool IsReadyAt(PlayerId seat) => Joined.FirstOrDefault(p => p.Seat == seat)?.Ready == true;

    /// <summary>The colours of the game played on other computers that nobody has taken yet.</summary>
    public int OpenColours => Lobby.Open.Count();

    private IEnumerable<Peer> Joined => _peers.Where(p => p.Name is not null && !p.Connection.IsClosed);

    /// <summary>The clock for <see cref="NetLimits"/> (tests set their own); the game's host gets it too.</summary>
    internal TimeProvider Time { get; set; } = TimeProvider.System;

    /// <summary>
    /// Takes a new link; the player is in the lobby once its <see cref="JoinRequest"/> arrives, which must come within
    /// <see cref="NetLimits.JoinTimeout"/>. Turned away while <see cref="NetLimits.MaxUnjoined"/> other links wait to join.
    /// </summary>
    public void Accept(INetConnection connection)
    {
        ObjectDisposedException.ThrowIf(_done, this);
        if (NetLimits.AdmitNew(connection, _peers.Count(p => p.Name is null && !p.Connection.IsClosed)))
        {
            _peers.Add(new Peer(connection) { Arrived = Time.GetUtcNow() });
        }
    }

    /// <summary>
    /// The game as the host has set it up: the map, the settings and the colours (a remote colour's <see cref="LobbySeat.Player"/> is
    /// filled in here). Players whose colour is no longer remote wait for another; waiting players take the open ones.
    /// </summary>
    public void SetGame(KeyedLine game, IReadOnlyList<KeyedLine> settings, IReadOnlyList<LobbySeat> seats)
    {
        var nextSettings = settings.ToArray();
        var nextSeats = seats.ToArray();
        var changed = _game != game || !_settings.SequenceEqual(nextSettings) || !_seats.SequenceEqual(nextSeats);
        (_game, _settings, _seats) = (game, nextSettings, nextSeats);
        foreach (var peer in Joined.Where(p => p.Seat is { } seat && !IsOpenOrTheirs(seat, p)))
        {
            peer.Seat = null;
            changed = true;
        }

        changed |= SeatWaiting();
        if (changed)
        {
            AdvanceRevision();
        }

        Send();
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>The host's player writes in the chat.</summary>
    public void Say(string text)
    {
        if (ChatText.Clean(text) is { } line)
        {
            Say(HostName, line);
        }
    }

    /// <summary>Handles what the players have sent (joins, colours, chat) and drops the links that went down.</summary>
    public void Poll()
    {
        var changed = false;
        var now = Time.GetUtcNow();
        foreach (var peer in _peers.ToList())
        {
            for (var taken = 0; taken < NetLimits.MaxMessagesPerPoll && !peer.Connection.IsClosed && peer.Connection.TryReceive(out var message); taken++)
            {
                changed |= Handle(peer, message);
            }

            if (peer.Name is null && !peer.Connection.IsClosed)
            {
                NetLimits.CloseIfLate(peer.Connection, peer.Arrived, now);
            }

            if (peer.Connection.IsClosed)
            {
                _peers.Remove(peer);
                if (peer.Name is not null)
                {
                    var hadSeat = peer.Seat is not null;
                    var why = ChatText.Clean(peer.Connection.CloseReason) ?? KeyedLine.Of("lan.closed.connection");
                    Announce(KeyedLine.Of("lan.chat.left-lobby", ("name", peer.Name), ("why", why)));
                    if (hadSeat)
                    {
                        AdvanceRevision();
                    }

                    changed = true;
                }
            }
        }

        if (SeatWaiting())
        {
            AdvanceRevision();
            changed = true;
        }
        if (changed || _resend)
        {
            Send();
        }
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Starts the LAN game: a <see cref="GameHost"/> for <paramref name="session"/> (built from the setup, not started yet), whose remote colours
    /// are the setup's; each seated player gets the game once it has started, a player without a colour is turned away. The lobby is done.
    /// </summary>
    /// <exception cref="ArgumentException">The game plays with other tables than the lobby let its players in with (ADR-780).</exception>
    public GameHost StartGame(GameSession session)
    {
        ObjectDisposedException.ThrowIf(_done, this);
        if (ContentDigest.Of(session.State.Content) != ContentDigest.Of(content))
        {
            throw new ArgumentException("The game plays with other content tables than its lobby.", nameof(session));
        }

        var host = new GameHost(session, _seats.Where(s => s.Kind == SeatKind.Remote).Select(s => s.Id), HostName) { Time = Time };
        foreach (var peer in _peers.Where(p => !p.Connection.IsClosed))
        {
            if (peer is { Name: { } name, Seat: { } seat })
            {
                host.Admit(peer.Connection, seat, name);
            }
            else
            {
                NetLimits.Refuse(peer.Connection, KeyedLine.Of("lan.refused.started"));
            }
        }

        _peers.Clear();
        _done = true;
        return host;
    }

    /// <summary>Closes every link of the lobby (the host went back); after <see cref="StartGame"/> the game's host holds them.</summary>
    public void Dispose()
    {
        foreach (var peer in _peers)
        {
            peer.Connection.Close(KeyedLine.Of("lan.closed.lobby"));
        }

        _peers.Clear();
        _done = true;
    }

    private bool Handle(Peer peer, NetMessage message)
    {
        switch (message)
        {
            case JoinRequest join when peer.Name is null:
                return Join(peer, join);
            case TakeSeat take when peer.Name is not null:
                if (IsOpenOrTheirs(take.Seat, peer) && peer.Seat != take.Seat)
                {
                    peer.Seat = take.Seat;
                    AdvanceRevision();
                    return true;
                }

                _resend = true;
                peer.Sent = null; // the lobby again, as it is
                return false;
            case LobbyReady ready when peer.Name is not null && peer.Seat is not null:
                if (ready.Revision == _revision && peer.Ready != ready.Ready)
                {
                    peer.Ready = ready.Ready;
                    return true;
                }

                return false;
            case ChatSay say when peer.Name is not null:
                if (ChatText.Clean(say.Text) is { } line && peer.Chat.Take(Time.GetUtcNow(), peer.Connection))
                {
                    Say(peer.Name, line);
                }

                return false;
            default:
                peer.Connection.Close(KeyedLine.Of("lan.closed.unexpected-by-host", ("message", message.GetType().Name)));
                return false;
        }
    }

    private bool Join(Peer peer, JoinRequest request)
    {
        if (NetSerializer.VersionRefusal(request, content) is { } reason)
        {
            NetLimits.Refuse(peer.Connection, reason);
            return false;
        }

        if (!Lobby.Open.Any() && Joined.Count(p => p.Seat is null) >= NetLimits.MaxWaitingForColour)
        {
            NetLimits.Refuse(peer.Connection, KeyedLine.Of("lan.refused.no-colour", ("players", NetLimits.MaxWaitingForColour)));
            return false;
        }

        peer.Name = ChatText.Clean(request.Name) ?? Texts.Line("lan.player");
        var previousSeat = peer.Seat;
        if (request.Seat is { } wanted && IsOpenOrTheirs(wanted, peer))
        {
            peer.Seat = wanted;
        }

        if (peer.Seat != previousSeat)
        {
            AdvanceRevision();
        }

        Announce(KeyedLine.Of("lan.chat.joined", ("name", peer.Name)));
        return true;
    }

    /// <summary>Whether <paramref name="seat"/> is a remote colour nobody else has taken.</summary>
    private bool IsOpenOrTheirs(PlayerId seat, Peer peer) =>
        _seats.Any(s => s.Id == seat && s.Kind == SeatKind.Remote) && Joined.All(p => p == peer || p.Seat != seat);

    /// <summary>Players without a colour take the open ones, in the order they joined.</summary>
    private bool SeatWaiting()
    {
        var changed = false;
        foreach (var peer in Joined.Where(p => p.Seat is null).ToList())
        {
            if (Lobby.Open.FirstOrDefault() is not { } open)
            {
                break;
            }

            peer.Seat = open.Id;
            changed = true;
        }

        return changed;
    }

    private void AdvanceRevision()
    {
        _revision = checked(_revision + 1);
        foreach (var peer in Joined)
        {
            peer.Ready = false;
        }
    }

    /// <summary>Sends each player the lobby, when it differs from what that player last got.</summary>
    private void Send()
    {
        _resend = false;
        var lobby = Lobby;
        foreach (var peer in Joined)
        {
            var update = new LobbyUpdate(lobby, peer.Seat, _revision);
            var text = System.Text.Encoding.UTF8.GetString(NetSerializer.Serialize(update));
            if (text != peer.Sent)
            {
                peer.Connection.Send(update);
                peer.Sent = text;
            }
        }
    }

    /// <summary>A player's line of the chat, for everyone in the lobby.</summary>
    private void Say(string from, string text)
    {
        Tell(new ChatLine(from, text));
        ChatReceived?.Invoke(from, text);
    }

    /// <summary>The lobby's own line of the chat (a join, a departure), which each computer reads in its own language.</summary>
    private void Announce(KeyedLine line)
    {
        Tell(new ChatNotice(line));
        ChatReceived?.Invoke("", ChatText.Of(line));
    }

    private void Tell(NetMessage message)
    {
        foreach (var peer in Joined)
        {
            peer.Connection.Send(message);
        }
    }

    private sealed class Peer(INetConnection connection)
    {
        public INetConnection Connection { get; } = connection;

        /// <summary>The player's name, once joined.</summary>
        public string? Name { get; set; }

        public PlayerId? Seat { get; set; }

        public bool Ready { get; set; }

        /// <summary>The lobby as last sent to this player.</summary>
        public string? Sent { get; set; }

        /// <summary>When the link came (it must join within <see cref="NetLimits.JoinTimeout"/>).</summary>
        public DateTimeOffset Arrived { get; init; }

        public ChatAllowance Chat { get; } = new();
    }
}

/// <summary>What a chat line may hold.</summary>
internal static class ChatText
{
    public const int MaxLength = 200;

    /// <summary>The text without control characters and surrounding blanks, cut to <see cref="MaxLength"/>; null when nothing is left.</summary>
    public static string? Clean(string? text)
    {
        var clean = new string((text ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length == 0 ? null : clean.Length > MaxLength ? clean[..MaxLength] : clean;
    }

    /// <summary>The game's own line as the chat shows it, in this computer's language: cleaned and cut like any other.</summary>
    public static string Of(KeyedLine line) => Clean(line.Text) ?? "";

    /// <summary>The line with every text in it cleaned and cut so; null for none.</summary>
    public static KeyedLine? Clean(KeyedLine? line) => line is null ? null
        : line with { Arguments = [.. line.Arguments.Select(a => a with { Text = a.Text is null ? null : Clean(a.Text) ?? "", Line = Clean(a.Line) })] };
}
