using EternalWars.Core.Domain.Localisation;
using System.Net.Sockets;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Network;
using EternalWars.Godot.Shared;
using EternalWars.Godot.UI.Setup;
using Godot;

namespace EternalWars.Game;

/// <summary>
/// LAN games (ADR-192 to ADR-196, ADR-452): Multiplayer on the main menu lists the games found on the network and hosts or joins one. The host
/// sets the game up on the new-game screen, which is its lobby (or picks a save and how its colours are played, on the saved-game screen): players
/// join, take open colours and chat, and the game starts with them seated. The host runs the game and plays the computer players; a client holds
/// only its player's view, which the host keeps up to date. The chat stays over the map and the battle during the game. A battle opens only on
/// the computers of its sides, each commanding its own. While a colour has nobody to play it the game is paused for everyone (the pause panel);
/// the host may let the computer play it. A client saves the host's record of the game. <c>--host[=port]</c> opens the host's lobby,
/// <c>--join=address[:port]</c> joins one (<c>--name=</c> names the player).
/// </summary>
internal sealed class NetworkComposer(GameParts parts, IGameFlow flow)
{
    /// <summary>How often the games on the network are asked for, in seconds.</summary>
    private const double ProbeSeconds = 1.5;

    /// <summary>Takes clients' connections while this computer hosts (lobby and game).</summary>
    private TcpGameListener? _listener;
    private bool _allowLiveClientSaves;
    private string? _reportedFault;
    private readonly Dictionary<string, string?> _tokens = [];
    private readonly List<ChatEntry> _chatHistory = [];
    private ChatPanel? _lobbyChat;
    private string _chatDraft = "";

    /// <summary>Answers the computers looking for games while this computer hosts.</summary>
    private LanAnnouncer? _announcer;

    /// <summary>The lobby this computer hosts, until its game starts.</summary>
    private LobbyHost? _lobby;

    /// <summary>Looks for games while the Multiplayer screen is shown.</summary>
    private LanBrowser? _browser;
    private double _probeClock;
    private MultiplayerScreen? _multiplayer;

    private sealed record ChatEntry(string From, string Text);

    /// <summary>The joined player's lobby screen; null once the game is shown or the player went back.</summary>
    private LobbyScreen? _joining;

    /// <summary>The player's name in LAN games, as last typed (or <c>--name=</c>, or the computer's user name).</summary>
    private string _playerName = LaunchArguments.PlayerName ?? System.Environment.UserName;

    /// <summary>Multiplayer: the player's name, Host a game, the games found on the network, an address to type.</summary>
    public void ShowMultiplayer()
    {
        flow.LeaveGame();
        var screen = new MultiplayerScreen();
        parts.Screens.ShowSetup(screen, back: flow.ShowMainMenu);
        screen.Bind(_playerName);
        _multiplayer = screen;
        screen.BackRequested += flow.ShowMainMenu;
        screen.HostRequested += name =>
        {
            _playerName = name;
            HostLobby(saved: false, screen.AllowLiveClientSaves);
        };
        screen.HostSavedRequested += name =>
        {
            _playerName = name;
            HostLobby(saved: true, screen.AllowLiveClientSaves);
        };
        screen.JoinRequested += (name, address) =>
        {
            _playerName = name;
            JoinGame(address);
        };
        try
        {
            _browser = new LanBrowser();
            _probeClock = ProbeSeconds; // ask at once
        }
        catch (SocketException e)
        {
            screen.ShowMessage(Texts.Line("lan.search.error", ("error", e.Message)));
        }
    }

    /// <summary>
    /// The host's lobby: the new-game screen as a LAN host's (or, <paramref name="saved"/>, the saved-game screen), with the chat; players join
    /// while the host sets the game up. A port already in use (another game hosting on this computer) is said on the Multiplayer screen.
    /// </summary>
    public void HostLobby(bool saved, bool allowLiveClientSaves = false)
    {
        _allowLiveClientSaves = allowLiveClientSaves;
        _reportedFault = null;
        StopNetwork(keep: null);
        try
        {
            _listener = new TcpGameListener(LaunchArguments.HostPort ?? TcpGameListener.DefaultPort);
        }
        catch (SocketException e)
        {
            ShowMultiplayer();
            _multiplayer?.ShowMessage(Texts.Line("lan.host.error", ("port", LaunchArguments.HostPort ?? TcpGameListener.DefaultPort), ("error", e.Message)));
            return;
        }

        try
        {
            _announcer = new LanAnnouncer(new LanGameInfo(NetSerializer.ProtocolVersion, _playerName, "", 0, _listener.Port, Started: false));
        }
        catch (SocketException e)
        {
            GD.PushWarning($"LAN discovery is off: {e.Message}"); // players can still type the address
        }

        var lobby = new LobbyHost(_playerName, GameContent.All);
        _lobby = lobby;
        var addresses = LanAnnouncer.LocalAddresses();
        var port = _listener.Port == TcpGameListener.DefaultPort ? "" : $":{_listener.Port}";
        var hosting = new LanHosting(_playerName, addresses.Count == 0 ? Texts.Line("lan.unavailable") : string.Join(", ", addresses.Select(a => a + port)));
        if (saved)
        {
            flow.ShowSavedGame(hosting, loaded: null, screen =>
            {
                screen.LanChanged += setup => SetLobbyGame(lobby, setup);
                lobby.Changed += () =>
                {
                    screen.ShowLanPlayers(lobby.PlayerAt, lobby.IsReadyAt);
                    screen.ShowLanWaiting(lobby.Lobby.Waiting);
                };
                BeginChatSession(screen.Chat, Texts.Line("lan.hosting.saved"));
                lobby.ChatReceived += AddChat;
                screen.Chat.Said += lobby.Say;
            });
            return;
        }

        var setup = new NewGameScreen { Lan = hosting };
        parts.Screens.ShowSetup(setup, back: ShowMultiplayer);
        flow.BindNewGame(setup);
        setup.BackRequested += ShowMultiplayer;
        setup.LanChanged += lan => SetLobbyGame(lobby, lan);
        lobby.Changed += () =>
        {
            setup.ShowLanPlayers(lobby.PlayerAt, lobby.IsReadyAt);
            setup.ShowLanWaiting(lobby.Lobby.Waiting);
        };
        BeginChatSession(setup.Chat, Texts.Line("lan.hosting"));
        lobby.ChatReceived += AddChat;
        setup.Chat.Said += lobby.Say;
    }

    /// <summary>The game as the host has set it up, for the joined players.</summary>
    private void SetLobbyGame(LobbyHost lobby, LanSetup setup) => lobby.SetGame(
        setup.Game,
        setup.Settings,
        [.. setup.Seats.Select(s => new LobbySeat(s.Id, s.Colour, KindOf(s.Kind), s.Kind == LanSeatKind.Here ? _playerName : null, s.Details))]);

    private static SeatKind KindOf(LanSeatKind kind) => kind switch
    {
        LanSeatKind.Here => SeatKind.Host,
        LanSeatKind.Remote => SeatKind.Remote,
        _ => SeatKind.Computer,
    };

    /// <summary>The lobby this computer hosts, taken to start its game (<see cref="HostLobbyGame"/>); null when none is hosted.</summary>
    public LobbyHost? TakeLobby()
    {
        var lobby = _lobby;
        _lobby = null;
        return lobby;
    }

    /// <summary>
    /// The lobby's game is starting with <paramref name="session"/> (not started yet): its host takes the seated players, who get the game once
    /// it has started. Without a lobby nothing is hosted.
    /// </summary>
    public void HostLobbyGame(GameSession session, LobbyHost? lobby)
    {
        if (lobby is null)
        {
            return;
        }

        var host = parts.Host = lobby.StartGame(session);
        host.AllowLiveClientSaves = _allowLiveClientSaves;
        host.RecordOf = name => GameReplay.Record(parts.InitialMap, parts.Session, name, parts.Generated); // a client's save or replay (ADR-196)
        _chatDraft = _lobbyChat?.Draft ?? _chatDraft;
        host.ChatReceived += AddChat;
        host.PauseChanged += ShowPause;
        host.SessionReplaced += session => flow.BeginGame(session, parts.InitialMap, resume: true); // a simultaneous day played again (ADR-197)
    }

    /// <summary>
    /// Connects to the host at <paramref name="address"/> (<c>name</c> or <c>name:port</c>), joins its lobby or its game. The connection is made
    /// on a task (P27): the lobby screen says it is joining meanwhile, and <see cref="FinishJoin"/> takes the link in a later frame.
    /// </summary>
    public void JoinGame(string address)
    {
        StopNetwork(keep: null);
        var screen = new LobbyScreen();
        BeginChatSession(screen.Chat, initialLine: null);
        screen.Chat.SetInputEnabled(false);
        _joining = screen;
        parts.Screens.ShowSetup(screen, back: ShowMultiplayer);
        screen.BackRequested += ShowMultiplayer;

        var (hostName, port) = LanAddress.Parse(address);
        var cancel = new CancellationTokenSource();
        _connecting = new PendingJoin(TcpConnection.ConnectAsync(hostName, port, TimeSpan.FromSeconds(5), cancel.Token), cancel, screen, hostName, port);
        screen.ShowMessage(Texts.Line("lan.joining", ("host", hostName), ("port", port)));
    }

    /// <summary>A connection to a host being made (<see cref="JoinGame"/>), for the lobby screen it was asked from.</summary>
    private sealed record PendingJoin(Task<TcpConnection> Connecting, CancellationTokenSource Cancel, LobbyScreen Screen, string HostName, int Port);

    /// <summary>The connection <see cref="JoinGame"/> is making; null when none is.</summary>
    private PendingJoin? _connecting;

    /// <summary>Once a frame: a connection to a host that is made, or that failed, goes on to join, or says why on the lobby screen.</summary>
    private void FinishJoin()
    {
        if (_connecting is not { Connecting.IsCompleted: true } pending)
        {
            return;
        }

        _connecting = null;
        pending.Cancel.Dispose();
        var (screen, hostName, port) = (pending.Screen, pending.HostName, pending.Port);
        if (pending.Connecting.Exception?.InnerException is { } failure)
        {
            if (failure is not (SocketException or TimeoutException or ArgumentException))
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(failure); // as the connection on the game's thread threw it
            }

            screen.ShowMessage(Texts.Line("lan.no.answer", ("host", hostName), ("port", port), ("error", failure.Message)));
            return;
        }

        var connection = pending.Connecting.Result;
        var client = new GameClient(connection, GameContent.All);
        parts.Client = client;
        screen.SeatRequested += client.TakeSeat;
        screen.ReadyRequested += client.SetLobbyReady;
        screen.Chat.Said += client.Say;
        client.LobbyChanged += () =>
        {
            screen.Chat.SetInputEnabled(true);
            screen.ShowMessage(Texts.Line("lan.lobby", ("player", client.Lobby!.Host), ("host", hostName), ("port", port)));
            screen.Show(ViewOf(client.Lobby, client.LobbySeat, client.LobbyRevision));
        };
        client.ChatReceived += AddChat;
        client.Joined += () =>
        {
            _tokens[$"{hostName}:{port}"] = client.RejoinToken;
            screen.Chat.SetInputEnabled(true);
            _chatDraft = screen.Chat.Draft;
            parts.Screens.CloseSetup();
            _joining = null;
            parts.Generated = null;
            parts.Campaign = null;
            flow.BeginGame(client.Session!, client.Ground!, resume: true);
            parts.Tell(Texts.Line("lan.joined", ("host", hostName), ("port", port), ("player", client.Session!.State.GetPlayer(client.Seat!.Value).Name)));
        };
        client.Disconnected += why =>
        {
            if (_joining is not null)
            {
                _joining.ShowMessage(Texts.Line("lan.rejected", ("host", hostName), ("port", port), ("reason", why)));
            }
            else
            {
                parts.MapInput?.Refused();
                parts.Tell(Texts.Line("lan.lost", ("reason", why)));
                AddChat("", Texts.Line("lan.lost", ("reason", why)));
            }
        };
        client.CommandRefused += why =>
        {
            parts.MapInput?.Refused();
            parts.Tell(why);
        };
        client.PauseChanged += ShowPause;
        client.Join(_playerName, rejoinToken: _tokens.GetValueOrDefault($"{hostName}:{port}"));
        screen.ShowMessage(Texts.Line("lan.joining", ("host", hostName), ("port", port)));
    }

    /// <summary>The lobby as the joined player sees it: connection, host, seats, readiness and any players waiting for a colour.</summary>
    private static LobbyView ViewOf(LobbyState lobby, PlayerId? mine, long revision) => new(
        lobby.Host,
        lobby.Game.Text,
        [.. lobby.Settings.Select(s => s.Text)],
        [
            .. lobby.Seats.Select(s => new LobbySeatView(
                s.Id,
                s.Colour,
                LanListing.WhoPlays(s),
                s.Details.Text,
                s.Kind switch
                {
                    SeatKind.Remote when s.Player is not null => Texts.Key(s.Ready ? "lan.ready" : "lan.not-ready"),
                    SeatKind.Remote => Texts.Key("lan.open"),
                    SeatKind.Host => Texts.Key("lan.host.seat"),
                    _ => Texts.Key("lan.computer.seat"),
                },
                CanTake: LanListing.CanTake(s),
                IsYours: s.Id == mine)),
        ],
        lobby.Waiting,
        mine,
        revision,
        lobby.Seats.FirstOrDefault(s => s.Id == mine)?.Ready == true);

    /// <summary>
    /// The chat in a LAN game, placed by the HUD's layout by the town list (Enter starts writing), and the pause card in the middle, over the battle too.
    /// </summary>
    public void BuildChat()
    {
        if (parts.Host is null && parts.Client is null)
        {
            parts.Chat = null;
            parts.Pause = null;
            return;
        }

        var top = new CanvasLayer { Name = "PauseLayer", Layer = 3 };
        parts.Game!.AddChild(top);
        var pause = parts.Pause = new PausePanel();
        top.AddChild(pause);
        pause.HandOverRequested += seat =>
        {
            if (parts.Host?.HandToComputer(seat) is { IsAccepted: false } refused)
            {
                parts.Tell(refused.Error ?? "");
            }
        };
        ShowPause();

        var layer = new CanvasLayer { Name = "Chat", Layer = 1 };
        parts.Game!.AddChild(layer);
        var chat = parts.Chat = new ChatPanel();
        foreach (var line in _chatHistory)
        {
            chat.Add(line.From, line.Text);
        }

        chat.Draft = _chatDraft;
        _chatDraft = "";
        _lobbyChat = null;
        layer.AddChild(chat);
        chat.OverTheMap();
        chat.Said += text =>
        {
            parts.Host?.Say(text);
            parts.Client?.Say(text);
        };
        chat.Add("", Texts.Line("lan.send"));
    }

    /// <summary>The pause card as the game stands: why it is paused and, on the host, the colours the computer may take over; the map dimmed behind it.</summary>
    private void ShowPause()
    {
        if (parts.Host is { } host)
        {
            var waiting = host.Waiting.Select(w => new PausedColour(w.Seat, host.Session.State.GetPlayer(w.Seat).Name, w.Reason.Text)).ToArray();
            parts.Pause?.ShowPause(
                host.PauseReason?.Text,
                waiting,
                waiting);
        }
        else if (parts.Client is not null)
        {
            parts.Pause?.ShowPause(
                parts.Client.Paused?.Text,
                parts.Client.PausedWaiting.Select(w => new PausedColour(w.Seat, w.Player, w.Reason.Text)).ToArray(),
                []);
        }

        if (GodotObject.IsInstanceValid(parts.Hud))
        {
            parts.Hud.Paused = parts.Pause?.Visible == true;
        }
    }

    private void BeginChatSession(ChatPanel panel, string? initialLine)
    {
        _chatHistory.Clear();
        _chatDraft = "";
        _lobbyChat = panel;
        if (initialLine is not null)
        {
            AddChat("", initialLine);
        }
    }

    private void AddChat(string from, string text)
    {
        if (_chatHistory.Count >= ChatPanel.MaxLines)
        {
            _chatHistory.RemoveAt(0);
        }

        _chatHistory.Add(new ChatEntry(from, text));
        var panel = _lobbyChat ?? parts.Chat;
        if (panel is not null && GodotObject.IsInstanceValid(panel))
        {
            panel.Add(from, text);
        }
    }

    /// <summary>Once a frame: new connections, what the clients or the host have sent, the games on the network.</summary>
    public void Poll(double delta)
    {
        FinishJoin();
        if ((_listener?.Fault ?? _announcer?.Fault) is { } fault && fault != _reportedFault)
        {
            _reportedFault = fault;
            GD.PushWarning(fault);
            parts.Tell(fault);
        }
        while (_listener is not null && _listener.TryAccept(out var connection))
        {
            LanAccept.Route(connection, _lobby, parts.Host);
        }

        _lobby?.Poll();
        parts.Host?.Poll();
        parts.Client?.Poll();
        Announce();
        if (_browser is not null && (_probeClock += delta) >= ProbeSeconds)
        {
            _probeClock = 0;
            if (_browser.Poll())
            {
                _multiplayer?.ShowGames([.. _browser.Games.Select(Listing)]);
            }

            _browser.Probe();
        }
    }

    /// <summary>What the host tells the computers looking for games: its lobby, or its game and the colours waiting for a player.</summary>
    private void Announce()
    {
        if (_announcer is not null)
        {
            _announcer.Info = LanAnnouncer.Describe(_announcer.Info, _lobby, parts.Host, parts.InitialMap?.Name);
        }
    }

    private LanGameListing Listing(LanGameFound game) => new(game.Address, LanListing.Describe(game), LanListing.CanJoin(game, _tokens.GetValueOrDefault(game.Address) is not null));

    /// <summary>
    /// Leaves the LAN game, unless it is <paramref name="keep"/>'s (a game shown again keeps its host or its link); the lobby, the search for
    /// games and, once nothing is hosted (and the lobby's game is not about to be, <paramref name="listening"/>), the listener and the announcer
    /// close.
    /// </summary>
    public void StopNetwork(GameSession? keep, bool listening = false)
    {
        CancelJoin();
        if (parts.Host is not null && parts.Host.Session != keep)
        {
            parts.Host.Dispose();
            parts.Host = null;
        }

        if (parts.Client is not null && (parts.Client.Session is null || parts.Client.Session != keep))
        {
            parts.Client.Dispose();
            parts.Client = null;
            _joining = null;
        }

        _lobby?.Dispose();
        _lobby = null;
        _browser?.Dispose();
        _browser = null;
        _multiplayer = null;
        if (parts.Host is null && !listening)
        {
            _announcer?.Dispose();
            _announcer = null;
            _listener?.Dispose();
            _listener = null;
        }
    }

    /// <summary>
    /// The player went back (or elsewhere) while <see cref="JoinGame"/> was connecting: the connection is cancelled, and a link made anyway, just
    /// before the cancel, is closed when it comes.
    /// </summary>
    private void CancelJoin()
    {
        if (_connecting is not { } pending)
        {
            return;
        }

        _connecting = null;
        pending.Cancel.Cancel();
        pending.Connecting.ContinueWith(
            static (connecting, cancel) =>
            {
                ((CancellationTokenSource)cancel!).Dispose();
                if (connecting.IsCompletedSuccessfully)
                {
                    connecting.Result.Dispose();
                }

                _ = connecting.Exception; // observed: a failure after the player went back is nobody's news
            },
            pending.Cancel,
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
    }
}
