using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace EternalWars.Core.Network;

/// <summary>
/// What a LAN host tells the computers looking for games (ADR-194): its version, its player, the game, how many colours wait for a player, the TCP
/// port to join on and whether the game has started (a dropped player joins it again).
/// </summary>
public sealed record LanGameInfo(int Protocol, string Host, string Game, int OpenColours, int Port, bool Started);

/// <summary>A game found on the LAN: the address to join (<c>192.168.1.20:47820</c>) and what its host said.</summary>
public sealed record LanGameFound(string Address, LanGameInfo Info);

/// <summary>
/// The host's side of LAN discovery (ADR-194): listens on a UDP port (<see cref="DefaultPort"/>) for the probes of <see cref="LanBrowser"/>s and
/// answers each with <see cref="Info"/>: only the probe itself, from this computer or a private or link-local network (<see cref="Answers"/>). It
/// answers on a background thread; <see cref="Info"/> is a whole record, replaced at once.
/// </summary>
public sealed class LanAnnouncer : IDisposable
{
    /// <summary>The discovery port: the game's TCP port plus one.</summary>
    public const int DefaultPort = TcpGameListener.DefaultPort + 1;

    /// <summary>What a browser sends.</summary>
    internal static readonly byte[] Probe = "EternalWars?"u8.ToArray();

    private readonly UdpClient _udp;
    private volatile LanGameInfo _info;

    /// <param name="info">What to answer.</param>
    /// <param name="port">The discovery port; 0 takes any free one (tests).</param>
    public LanAnnouncer(LanGameInfo info, int port = DefaultPort)
    {
        _info = info;
        _udp = new UdpClient(AddressFamily.InterNetwork);
        _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); // two hosts on one computer
        _udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
        Port = ((IPEndPoint)_udp.Client.LocalEndPoint!).Port;
        _ = Task.Run(AnswerAsync);
    }

    public int Port { get; }

    /// <summary>What the host answers now.</summary>
    public LanGameInfo Info
    {
        get => _info;
        set => _info = value;
    }

    /// <summary>
    /// What a host answers (ADR-194, ADR-222), from what it answered before (<paramref name="info"/>: its version, player and port): while it holds
    /// a <paramref name="lobby"/>, the lobby's game and its open colours, not started; while it hosts a game, the game's map
    /// (<paramref name="gameName"/>) and the remote colours without a player that are still in the game, started; else no open colour. The game's
    /// name goes in this computer's language: every version of the game reads the answer.
    /// </summary>
    public static LanGameInfo Describe(LanGameInfo info, LobbyHost? lobby, GameHost? host, string? gameName) =>
        lobby is not null
            ? info with { Game = lobby.Lobby.Game.Text, OpenColours = lobby.OpenColours, Started = false }
            : host is not null
                ? info with
                {
                    Game = gameName ?? "",
                    OpenColours = host.RemoteSeats.Count(s => host.PlayerAt(s) is null && !host.Session.State.GetPlayer(s).IsDefeated),
                    Started = true,
                }
                : info with { OpenColours = 0 };

    /// <summary>This computer's IPv4 addresses on its networks (what a player types to join it), loopback left out.</summary>
    public static IReadOnlyList<string> LocalAddresses()
    {
        try
        {
            return
            [
                .. System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                    .Select(a => a.Address)
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                    .Select(a => a.ToString())
                    .Distinct(),
            ];
        }
        catch (System.Net.NetworkInformation.NetworkInformationException)
        {
            return [];
        }
    }

    private volatile bool _stopped;
    private volatile string? _fault;
    public string? Fault => _fault;

    public void Dispose()
    {
        _stopped = true;
        _udp.Dispose();
    }

    /// <summary>
    /// Whether a datagram is answered: only the probe itself, byte for byte, from this computer or a private or link-local network address. The
    /// answer is bigger than the probe, so a host must not answer whatever comes from anywhere (a forged sender would aim it at someone else).
    /// </summary>
    internal static bool Answers(ReadOnlySpan<byte> datagram, IPAddress from) => datagram.SequenceEqual(Probe) && IsOnLocalNetwork(from);

    /// <summary>Whether <paramref name="address"/> is this computer's, or one of a private or link-local network (RFC 1918, RFC 3927, RFC 4193).</summary>
    internal static bool IsOnLocalNetwork(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal || address.IsIPv6UniqueLocal;
        }

        Span<byte> bytes = stackalloc byte[4];
        return address.TryWriteBytes(bytes, out _)
               && (bytes[0] == 10
                   || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
                   || (bytes[0] == 192 && bytes[1] == 168)
                   || (bytes[0] == 169 && bytes[1] == 254));
    }

    private async Task AnswerAsync()
    {
        while (true)
        {
            try
            {
                var probe = await _udp.ReceiveAsync();
                if (Answers(probe.Buffer, probe.RemoteEndPoint.Address))
                {
                    await _udp.SendAsync(JsonSerializer.SerializeToUtf8Bytes(_info), probe.RemoteEndPoint);
                }
            }
            catch (SocketException e) when (e.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionAborted or SocketError.NetworkUnreachable or SocketError.HostUnreachable)
            {
                // A browser that has gone away (Windows reports it on the next receive).
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException)
            {
                if (!_stopped)
                {
                    _fault = e.Message;
                }

                return;
            }
        }
    }
}

/// <summary>
/// Looks for LAN games (ADR-194): <see cref="Probe"/> asks every host on the network (a broadcast) and on this computer; the answers arrive in the
/// background and <see cref="Poll"/> takes them in on the caller's thread. A game that has not answered the last two probes is dropped. Only
/// answers from this computer and private or link-local networks are kept, at most <see cref="NetLimits.MaxAnswersWaiting"/> waiting and
/// <see cref="NetLimits.MaxGamesFound"/> games, their names cut to <see cref="NetLimits.MaxDiscoveryText"/>.
/// </summary>
public sealed class LanBrowser : IDisposable
{
    private readonly UdpClient _udp;
    private readonly int _port;
    private readonly ConcurrentQueue<(IPEndPoint From, LanGameInfo Info)> _answers = new();
    private readonly Dictionary<string, (LanGameFound Game, int Round)> _found = [];
    private readonly HashSet<IPAddress> _localAddresses = [];
    private int _round;

    /// <param name="port">The hosts' discovery port.</param>
    public LanBrowser(int port = LanAnnouncer.DefaultPort) : this(port, [])
    {
    }

    internal LanBrowser(int port, IEnumerable<IPAddress> localAddresses)
    {
        _port = port;
        _localAddresses.UnionWith(localAddresses);
        _udp = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
        _udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        _ = Task.Run(ListenAsync);
    }

    /// <summary>The answers waiting for <see cref="Poll"/>.</summary>
    internal int AnswersWaiting => _answers.Count;

    /// <summary>The games found, by remote endpoint or by this computer's game port.</summary>
    public IReadOnlyList<LanGameFound> Games => [.. _found.Values.Select(f => f.Game).OrderBy(g => g.Info.Host).ThenBy(g => g.Address)];

    /// <summary>Asks the hosts for their games again.</summary>
    public void Probe()
    {
        _round++;
        Send(IPAddress.Broadcast);
        var localAddresses = new HashSet<IPAddress>();
        var foundAllAdapters = true;
        try
        {
            foreach (var adapter in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                {
                    continue;
                }

                foreach (var local in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (local.Address.AddressFamily != AddressFamily.InterNetwork || local.PrefixLength is < 1 or > 30 || IPAddress.IsLoopback(local.Address)
                        || !LanAnnouncer.IsOnLocalNetwork(local.Address))
                    {
                        continue;
                    }

                    localAddresses.Add(local.Address);
                    var bytes = local.Address.GetAddressBytes();
                    var mask = local.IPv4Mask.GetAddressBytes();
                    for (var i = 0; i < bytes.Length; i++)
                    {
                        bytes[i] |= (byte)~mask[i];
                    }

                    Send(new IPAddress(bytes));
                }
            }
        }
        catch (System.Net.NetworkInformation.NetworkInformationException)
        {
            // An adapter disappeared. The limited broadcast still went out.
            foundAllAdapters = false;
        }

        if (foundAllAdapters)
        {
            _localAddresses.Clear();
            _localAddresses.UnionWith(localAddresses);
        }

        Send(IPAddress.Loopback);
    }

    /// <summary>Takes in the answers that have arrived and drops the games that stopped answering; true when <see cref="Games"/> changed.</summary>
    public bool Poll()
    {
        var changed = false;
        while (_answers.TryDequeue(out var answer))
        {
            var loopback = IPAddress.IsLoopback(answer.From.Address);
            var local = loopback || _localAddresses.Contains(answer.From.Address);
            var address = $"{answer.From.Address}:{answer.Info.Port}";
            var key = local ? $"local:{answer.Info.Port}" : address;
            var game = new LanGameFound(address, answer.Info);

            if (local && _found.TryGetValue(key, out var knownLocal))
            {
                // Keep the first network address, but replace a loopback address when one arrives.
                if (!knownLocal.Game.Address.StartsWith("127.", StringComparison.Ordinal) || loopback)
                {
                    game = game with { Address = knownLocal.Game.Address };
                }
            }

            if (_found.Count >= NetLimits.MaxGamesFound && !_found.ContainsKey(key))
            {
                continue; // a list that long is no LAN's: the games already listed stay
            }

            changed |= !_found.TryGetValue(key, out var known) || known.Game != game;
            _found[key] = (game, _round);
        }

        foreach (var stale in _found.Where(f => f.Value.Round < _round - 2).Select(f => f.Key).ToList())
        {
            _found.Remove(stale);
            changed = true;
        }

        return changed;
    }

    public void Dispose() => _udp.Dispose();

    /// <summary>
    /// Keeps a datagram that arrived for <see cref="Poll"/> when it is a host's answer from this computer or a private or link-local network
    /// (<see cref="LanAnnouncer.IsOnLocalNetwork"/>), its names cut to <see cref="NetLimits.MaxDiscoveryText"/>; while
    /// <see cref="NetLimits.MaxAnswersWaiting"/> wait already, it is dropped (the host answers the next probe again).
    /// </summary>
    internal void Take(byte[] datagram, IPEndPoint from)
    {
        if (_answers.Count >= NetLimits.MaxAnswersWaiting || !LanAnnouncer.IsOnLocalNetwork(from.Address))
        {
            return;
        }

        LanGameInfo? info;
        try
        {
            info = JsonSerializer.Deserialize<LanGameInfo>(datagram);
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            return; // not a host's answer
        }

        if (info is not null)
        {
            _answers.Enqueue((from, info with { Host = Cut(info.Host), Game = Cut(info.Game) }));
        }

        static string Cut(string? text) =>
            text is null ? "" : text.Length > NetLimits.MaxDiscoveryText ? text[..NetLimits.MaxDiscoveryText] : text;
    }

    private void Send(IPAddress to)
    {
        try
        {
            _udp.Send(LanAnnouncer.Probe, LanAnnouncer.Probe.Length, new IPEndPoint(to, _port));
        }
        catch (SocketException)
        {
            // No network to broadcast on: this computer's hosts still answer the loopback probe.
        }
    }

    private async Task ListenAsync()
    {
        while (true)
        {
            try
            {
                var answer = await _udp.ReceiveAsync();
                Take(answer.Buffer, answer.RemoteEndPoint);
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset)
            {
                // A probe nobody listened to (Windows reports it on the next receive).
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException)
            {
                return; // closed
            }
        }
    }
}
