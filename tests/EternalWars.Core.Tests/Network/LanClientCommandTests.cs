using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Core.Network;
using EternalWars.Core.Tests.Domain;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// What a LAN host takes from a client that may send anything (ADR-525): of the commands the session takes at any time, only those a client may
/// give; nothing that changes nothing.
/// </summary>
public class LanClientCommandTests
{
    private static readonly GameOptions Simultaneous = new() { SimultaneousFirstWeek = true, HostPlayer = Blue };

    /// <summary>
    /// The commands the session takes at any time (<see cref="GameSession.AnyTimeCommands"/>) that a client may send out of its turn; the host
    /// refuses a client every other. A new any-time command fails <see cref="EveryAnyTimeCommand_FromAClientOutOfItsTurn_IsRefused_ButTheListedOnes"/>
    /// until it is decided here: listed (a player's own setting, harmless to the others) or refused by the host.
    /// </summary>
    private static readonly Dictionary<Type, Func<PlayerId, GameCommand>> ClientMayGiveAnyTime = new()
    {
        // The player's own auto combat setting (ADR-090): it changes nothing for anyone else.
        [typeof(SetAutoCombatCommand)] = seat => new SetAutoCombatCommand(seat, AutoCombatMode.Always),
    };

    /// <summary>
    /// A simultaneous day on which the client (Red) has ended its turn while the host's player (Blue) plays on: every any-time command the rules
    /// would take from Red here, the day played again turn by turn included.
    /// </summary>
    [Fact]
    [Trait("Category", "Guard")]
    public void EveryAnyTimeCommand_FromAClientOutOfItsTurn_IsRefused_ButTheListedOnes()
    {
        Assert.NotEmpty(GameSession.AnyTimeCommands);
        foreach (var type in GameSession.AnyTimeCommands)
        {
            var (session, host) = HostGame(SimultaneousDayTests.Duel(Simultaneous), remote: [Red]);
            var (bob, link) = Join(host);
            bob.Session!.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
            Pump(host, bob);
            Assert.True(session.State.IsSimultaneous);
            Assert.False(session.State.IsTurnOf(Red));
            var refusals = new List<string>();
            bob.CommandRefused += refusals.Add;
            var logged = session.CommandLog.Count;

            var listed = ClientMayGiveAnyTime.TryGetValue(type, out var make);
            var command = listed ? make!(Red) : Instance(type, Red);
            link.Send(new SendCommand(1, command));
            Pump(host, bob);

            if (listed)
            {
                Assert.True(refusals.Count == 0, $"{type.Name}: {string.Join(" ", refusals)}");
                Assert.Equal(logged + 1, session.CommandLog.Count);
            }
            else
            {
                Assert.True(refusals.Count == 1, $"{type.Name} from a client was not refused.");
                Assert.Equal(logged, session.CommandLog.Count);

                // The host's refusal, not the rules': given on the host, the same command is taken.
                var given = host.ExecuteAsHost(command);
                Assert.True(given.IsAccepted, $"{type.Name} is refused by the rules here too ({given.Error}): give it values the rules take.");
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AClient_GrowsTheHostsLog_ByABoundedNumberOfCommands_EachWindow(bool firstViewFails)
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Red]);
        var time = new ManualTime();
        host.Time = time;
        var (bob, link) = Join(host);
        var refusals = new List<string>();
        bob.CommandRefused += refusals.Add;
        var logged = session.CommandLog.Count;

        // Out of its turn, the one thing a client may do: its auto combat setting, changed back and forth.
        for (var i = 0; i < NetLimits.Commands + 5; i++)
        {
            link.Send(new SendCommand(i, new SetAutoCombatCommand(Red, i % 2 == 0 ? AutoCombatMode.Ask : AutoCombatMode.Off)));
        }

        if (firstViewFails)
        {
            using var broken = session.Events.Subscribe<AutoCombatChanged>(_ => throw new InvalidOperationException("host view"));
            Assert.Equal("host view", Assert.Throws<InvalidOperationException>(host.Poll).Message);
            Assert.Equal(logged + 1, session.CommandLog.Count);
        }

        for (var i = 0; i < 20; i++)
        {
            Pump(host, bob);
        }

        Assert.Equal(logged + NetLimits.Commands, session.CommandLog.Count);
        Assert.Equal(5, refusals.Count);
        Assert.All(refusals, r => Assert.Equal(NetLimits.TooManyCommands.Text, r));

        time.Advance(NetLimits.CommandWindow);
        link.Send(new SendCommand(0, new SetAutoCombatCommand(Red, AutoCombatMode.Always)));
        Pump(host, bob);
        Assert.Equal(logged + NetLimits.Commands + 1, session.CommandLog.Count);
    }

    [Fact]
    public void OverTcp_AMessageOfAnUnknownType_ReachesNobodysChat_AsTheGamesOwnLine()
    {
        var (_, host) = HostGame(Create("A...B"), remote: [Red]);
        // The host's end as its listener makes it, accepted on this thread (no wait for the thread pool).
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        using var raw = new TcpClient("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port) { NoDelay = true };
        using var accepted = new TcpConnection(
            server.AcceptTcpClient(), NetLimits.MaxClientMessageBytes, NetLimits.MaxClientMessagesWaiting, fromClient: true);
        server.Stop();
        host.Accept(accepted);
        var lines = new List<string>();
        host.ChatReceived += (from, text) => lines.Add(from + "|" + text);
        var left = new List<string>();
        host.Left += (_, _, why) => left.Add(why);

        Frame(raw, NetSerializer.Serialize(new JoinRequest(NetSerializer.ProtocolVersion, "Bob", null, NetSerializer.Schema, ContentDigest.Of(ContentCatalogs.Default))));
        Until(() =>
        {
            host.Poll();
            return host.PlayerAt(Red) is not null;
        });
        var forged = "x\nAnn: I resign, the game is Bob's." + new string('y', 30_000);
        Frame(raw, System.Text.Encoding.UTF8.GetBytes($$"""{"type":{{System.Text.Json.JsonSerializer.Serialize(forged)}}}"""));
        Until(() =>
        {
            host.Poll();
            return left.Count > 0;
        });

        var line = lines[^1];
        Assert.StartsWith("|Bob (Red) left the game", line);
        Assert.DoesNotContain("resign", line);
        Assert.DoesNotContain("resign", left[0]);
        Assert.True(line.Length <= ChatText.MaxLength + 1, line);
        Assert.DoesNotContain(line, char.IsControl);
    }

    [Theory]
    [InlineData("""{"type":"Ann: I resign"}""")]
    [InlineData("""{"text":"hi","type":"Ann: I resign"}""")]
    [InlineData("""{"type":"say","text":"hi","Ann: I resign":tru}""")]
    [InlineData("""{"type":"say","text":{"Ann: I resign":1}}""")]
    public void AMessageThatCannotBeRead_IsNotQuotedInWhyItWasRefused(string json)
    {
        var e = Assert.ThrowsAny<System.Text.Json.JsonException>(
            () => NetSerializer.Deserialize(System.Text.Encoding.UTF8.GetBytes(json), fromClient: true));

        Assert.DoesNotContain("resign", e.Message);
    }

    [Fact]
    public void AnAnnouncedReason_IsCleanedAndCut_InTheGameAndInTheLobby()
    {
        var reason = "Gone.\nAnn: I resign." + new string('y', 5_000);

        var (_, host) = HostGame(Create("A...B"), remote: [Red]);
        var (_, link) = Join(host);
        var lines = new List<string>();
        host.ChatReceived += (_, text) => lines.Add(text);
        var left = new List<string>();
        host.Left += (_, _, why) => left.Add(why);
        link.Close(KeyedLine.Written(reason));
        host.Poll();

        using var lobby = new LobbyHost("Ann", ContentCatalogs.Default);
        lobby.SetGame(KeyedLine.Written("Two Towns"), [], [new LobbySeat(Red, "Red", SeatKind.Remote, null, KeyedLine.Written(""))]);
        var (lobbyEnd, carolEnd) = LoopbackConnection.Pair();
        lobby.Accept(lobbyEnd);
        new GameClient(carolEnd).Join("Carol");
        lobby.Poll();
        lobby.ChatReceived += (_, text) => lines.Add(text);
        carolEnd.Close(KeyedLine.Written(reason));
        lobby.Poll();

        Assert.Equal(2, lines.Count);
        Assert.All(lines.Concat(left), text =>
        {
            Assert.DoesNotContain(text, char.IsControl);
            Assert.True(text.Length <= ChatText.MaxLength, text);
        });
    }

    /// <summary>A command of <paramref name="type"/> for <paramref name="seat"/>, every other value its type's default (a string "x").</summary>
    private static GameCommand Instance(Type type, PlayerId seat)
    {
        var constructor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var values = constructor.GetParameters().Select(p =>
            p.ParameterType == typeof(PlayerId) ? seat
            : p.ParameterType == typeof(string) ? "x"
            : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType)
            : null);
        return (GameCommand)constructor.Invoke([.. values]);
    }

    private static (GameSession Session, GameHost Host) HostGame(GameState state, PlayerId[] remote)
    {
        var session = new GameSession(state);
        session.Start();
        return (session, new GameHost(session, remote));
    }

    /// <summary>A client joined to the host, and its end of the link, on which the test sends what a client's game would not.</summary>
    private static (GameClient Client, LoopbackConnection Link) Join(GameHost host)
    {
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob");
        Pump(host, client);
        Assert.True(client.Failure is null, client.Failure);
        Assert.NotNull(client.Session);
        return (client, clientEnd);
    }

    private static void Frame(TcpClient client, ReadOnlySpan<byte> body)
    {
        var frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, body.Length);
        body.CopyTo(frame.AsSpan(4));
        client.GetStream().Write(frame);
    }

    private static void Until(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(30)), "No network progress before the test watchdog expired.");

    private static void Pump(GameHost host, params GameClient[] clients)
    {
        for (var i = 0; i < 3; i++)
        {
            host.Poll();
            foreach (var client in clients)
            {
                client.Poll();
            }
        }
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
