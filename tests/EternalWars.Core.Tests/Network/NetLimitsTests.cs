using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// What a link may cost a LAN host (ADR-203): small messages from clients, a join within seconds, a few links waiting to join, a bounded share
/// of each frame, and the game's record at most every few seconds.
/// </summary>
public class NetLimitsTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(120000)]
    public void PooledFrameMatchesWireFormatAcrossBufferGrowth(int length)
    {
        var message = new ChatLine("Ž", new string('x', length));
        var payload = NetSerializer.Serialize(message);
        var frame = TcpConnection.Frame(message);
        Assert.Equal(payload.Length, BinaryPrimitives.ReadInt32BigEndian(frame));
        Assert.Equal(payload, frame[4..]);
    }

    [Fact]
    public void OverTcp_AClientsMessageLongerThanTheLimit_ClosesItsLink_BeforeItArrives()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var raw = new TcpClient("127.0.0.1", listener.Port);
        var accepted = Accept(listener);

        // Only the length is sent: the host must not wait for (or allocate) the body.
        Span<byte> header = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(header, NetLimits.MaxClientMessageBytes + 1);
        raw.GetStream().Write(header);

        Until(() => accepted.IsClosed);
        Assert.Contains("at most 65536", accepted.CloseReason?.Text);
    }

    [Fact]
    public void OverTcp_AMessageTheHostCannotRead_ClosesItsLink()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var raw = new TcpClient("127.0.0.1", listener.Port);
        var accepted = Accept(listener);

        Frame(raw, """{"type":"nothingKnown"}"""u8);

        Until(() => accepted.IsClosed);
    }

    [Fact]
    public void OverTcp_AClientFloodingTheHost_IsCutOff_OnceTooManyMessagesWait()
    {
        // A small cap, so the test does not hang on hundreds of reads on a busy machine; the host's links use MaxClientMessagesWaiting.
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var raw = new TcpClient("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port);
            using var accepted = new TcpConnection(server.AcceptTcpClient(), NetLimits.MaxClientMessageBytes, maxWaiting: 3, fromClient: true);
            var say = NetSerializer.Serialize(new ChatSay("hi"));

            for (var i = 0; i < 4; i++)
            {
                Frame(raw, say);
            }

            Until(() => accepted.IsClosed);
            Assert.Contains("More than 3 messages waiting", accepted.CloseReason?.Text);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void ALinkThatDoesNotJoin_IsTurnedAway_AfterTheJoinTimeout()
    {
        var (_, host, time) = HostGame();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        var client = new GameClient(clientEnd);
        host.Accept(hostEnd);

        time.Advance(NetLimits.JoinTimeout);
        host.Poll();
        Assert.False(hostEnd.IsClosed);

        time.Advance(TimeSpan.FromSeconds(1));
        host.Poll();
        client.Poll();

        Assert.True(hostEnd.IsClosed);
        Assert.Contains("No join request came within 10 seconds", client.Failure);
    }

    [Fact]
    public void AJoinedClient_HasNoJoinTimeout()
    {
        var (_, host, time) = HostGame();
        var bob = Join(host);

        time.Advance(TimeSpan.FromMinutes(5));
        Pump(host, bob);

        Assert.Null(bob.Failure);
        Assert.Equal("Bob", host.PlayerAt(Red));
    }

    [Fact]
    public void TooManyLinksWaitingToJoin_TurnAwayTheNextOne_UntilOneJoins()
    {
        var (_, host, _) = HostGame();
        var waiting = Enumerable.Range(0, NetLimits.MaxUnjoined).Select(_ => Connect(host)).ToList();

        var (late, lateClient) = Connect(host);
        lateClient.Poll();
        Assert.True(late.IsClosed);
        Assert.Contains("Too many players are joining", lateClient.Failure);
        Assert.All(waiting, w => Assert.False(w.HostEnd.IsClosed));

        waiting[0].Client.Join("Bob");
        Pump(host, waiting[0].Client);
        Assert.Equal("Bob", host.PlayerAt(Red));

        var (next, _) = Connect(host);
        Assert.False(next.IsClosed);
    }

    [Fact]
    public void TheHost_TakesABoundedNumberOfMessagesFromALink_EachPoll()
    {
        var (_, host, _) = HostGame();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var bob = new GameClient(clientEnd);
        bob.Join("Bob");
        Pump(host, bob);
        // Commands for another colour, each answered with a refusal (chat lines would run into the chat's own allowance).
        for (var i = 0; i < NetLimits.MaxMessagesPerPoll + 4; i++)
        {
            clientEnd.Send(new SendCommand(i, new EndTurnCommand(Blue)));
        }

        host.Poll();
        Assert.Equal(NetLimits.MaxMessagesPerPoll, Refusals(clientEnd));

        host.Poll();
        Assert.Equal(4, Refusals(clientEnd));
        Assert.False(hostEnd.IsClosed);

        static int Refusals(INetConnection client)
        {
            var count = 0;
            while (client.TryReceive(out var message))
            {
                count += message is CommandRefused ? 1 : 0;
            }

            return count;
        }
    }

    [Fact]
    public void OverTcp_AHostFloodingAClient_IsCutOff_OnceTooManyMessagesWait()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var client = TcpConnection.Connect("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(5));
            using var host = server.AcceptTcpClient();
            var one = TcpConnection.Frame(new GamePaused(null));
            var flood = new byte[one.Length * (NetLimits.MaxHostMessagesWaiting + 1)];
            for (var at = 0; at < flood.Length; at += one.Length)
            {
                one.CopyTo(flood, at);
            }

            host.GetStream().Write(flood); // the client never polls

            Until(() => client.IsClosed);
            Assert.Contains($"More than {NetLimits.MaxHostMessagesWaiting} messages waiting", client.CloseReason?.Text);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void OverTcp_MoreBytesWaitingToBeTakenThanTheCap_CloseTheLink()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var raw = new TcpClient("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port) { NoDelay = true };
            using var client = new TcpConnection(server.AcceptTcpClient(), maxBytesWaiting: 1000);
            var line = TcpConnection.Frame(new ChatLine("", new string('x', 400)));

            // Two fit; taken, they leave room for two more.
            for (var round = 0; round < 2; round++)
            {
                raw.GetStream().Write(line);
                raw.GetStream().Write(line);
                var taken = 0;
                Until(() => (taken += client.TryReceive(out _) ? 1 : 0) == 2);
                Assert.False(client.IsClosed, client.CloseReason?.Text);
            }

            for (var i = 0; i < 3; i++)
            {
                raw.GetStream().Write(line);
            }

            Until(() => client.IsClosed);
            Assert.Contains("More than 1000 bytes of messages waiting", client.CloseReason?.Text);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void OverTcp_AClientThatStopsReading_DoesNotHoldUpTheHostsSends_AndIsCutOff()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var raw = new TcpClient("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port);
            var clock = new LinkClock();
            using var entered = new ManualResetEventSlim();
            async ValueTask Block(ReadOnlyMemory<byte> data, CancellationToken token)
            {
                entered.Set();
                await Task.Delay(Timeout.Infinite, token);
            }

            var timeout = TimeSpan.FromSeconds(30);
            using var host = new TcpConnection(server.AcceptTcpClient(), clock, Block, sendTimeout: timeout);
            var line = new ChatLine("", new string('x', 20_000));
            host.Send(line);
            Assert.True(entered.Wait(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken));
            for (var i = 1; i < 200; i++)
            {
                host.Send(line);
            }

            Assert.False(host.IsClosed);
            clock.Expire(timeout);
            Until(() => host.IsClosed);
            Assert.Contains("the other side stopped reading", host.CloseReason?.Text);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void AnIdleLinkSendsAnEmptyFrameAndBoundsItsReceiveWait()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        using var raw = new TcpClient("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port) { ReceiveTimeout = 12_000 };
        using var socket = server.AcceptTcpClient();
        var clock = new LinkClock();
        using var link = new TcpConnection(socket, clock);
        clock.Expire(TimeSpan.FromSeconds(5));
        Assert.InRange(socket.ReceiveTimeout, 20_000, 21_000);
        Span<byte> frame = stackalloc byte[4];
        raw.GetStream().ReadExactly(frame);
        Assert.Equal(0, BinaryPrimitives.ReadInt32BigEndian(frame));
        raw.GetStream().Write(frame);
        raw.GetStream().Write(TcpConnection.Frame(new ChatLine("", "after ping")));
        NetMessage? received = null;
        Until(() => link.TryReceive(out received));
        Assert.Equal(new ChatLine("", "after ping"), received);
    }

    [Fact]
    public void OverTcp_ALinkIdleForLongerThanTheSendTimeout_StillSends()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var client = TcpConnection.Connect("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(5));
            var clock = new LinkClock();
            using var sender = new TcpConnection(server.AcceptTcpClient(), clock, sendTimeout: TimeSpan.FromMilliseconds(200));

            sender.Send(new ChatLine("", "first"));
            NetMessage? got = null;
            Until(() => client.TryReceive(out got));
            clock.Expire(TimeSpan.FromSeconds(5)); // an idle heartbeat, well beyond the send deadline

            sender.Send(new ChatLine("", "second"));
            Until(() => client.TryReceive(out got) || sender.IsClosed);
            Assert.False(sender.IsClosed, sender.CloseReason?.Text);
            Assert.Equal(new ChatLine("", "second"), got);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void OverTcp_MoreWaitingToSendThanTheCap_ClosesTheLinkAtOnce()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var raw = new TcpClient { ReceiveBufferSize = 1024 };
            raw.Connect(IPAddress.Loopback, ((IPEndPoint)server.LocalEndpoint).Port);
            var socket = server.AcceptTcpClient();
            socket.SendBufferSize = 1024;
            using var host = new TcpConnection(socket, maxBytesWaitingToSend: 100_000);
            var line = new ChatLine("", new string('x', 20_000));

            for (var i = 0; i < 20 && !host.IsClosed; i++)
            {
                host.Send(line);
            }

            Assert.True(host.IsClosed);
            Assert.Contains("More than 100000 bytes wait to be sent", host.CloseReason?.Text);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void OverTcp_WhatWasSentBeforeTheLinkCloses_StillArrives()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var client = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
        var host = Accept(listener);

        host.Send(new JoinRefused("No."));
        host.Close(KeyedLine.Written("No."));

        NetMessage? got = null;
        Until(() => client.TryReceive(out got));
        Assert.Equal(new JoinRefused("No."), got);
        Until(() => client.IsClosed);
    }

    [Fact]
    public void TheChat_DropsAPlayersLinesBeyondTheAllowance_TellingThePlayerOnce()
    {
        var (_, host, time) = HostGame();
        var bob = Join(host);
        var lines = new List<string>();
        host.ChatReceived += (from, text) => lines.Add($"{from}: {text}");
        var heard = new List<string>();
        bob.ChatReceived += (from, text) => heard.Add($"{from}: {text}");

        for (var i = 0; i < NetLimits.ChatLines + 3; i++)
        {
            bob.Say($"line {i}");
        }

        Pump(host, bob);
        Assert.Equal(NetLimits.ChatLines, lines.Count);
        Assert.Equal(1, heard.Count(h => h == ": " + Texts.Line("lan.chat.too-fast")));

        time.Advance(NetLimits.ChatWindow);
        bob.Say("again");
        Pump(host, bob);
        Assert.Equal("Bob: again", lines[^1]);
    }

    [Fact]
    public void TheLobbysChat_HasTheSameAllowance()
    {
        var time = new ManualTime();
        using var lobby = new LobbyHost("Ann", ContentCatalogs.Default) { Time = time };
        lobby.SetGame(KeyedLine.Written("Two Towns"), [], [new LobbySeat(Red, "Red", SeatKind.Remote, null, KeyedLine.Written(""))]);
        var lines = new List<string>();
        lobby.ChatReceived += (from, _) => lines.Add(from);
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        lobby.Accept(hostEnd);
        var bob = new GameClient(clientEnd);
        bob.Join("Bob");
        lobby.Poll();

        for (var i = 0; i < NetLimits.ChatLines + 3; i++)
        {
            bob.Say($"line {i}");
        }

        lobby.Poll();
        Assert.Equal(NetLimits.ChatLines, lines.Count(from => from == "Bob"));
    }

    [Fact]
    public void TheLobby_TurnsAwayAJoiningPlayer_WhenNoColourIsOpenAndTooManyWait()
    {
        using var lobby = new LobbyHost("Ann", ContentCatalogs.Default) { Time = new ManualTime() };
        lobby.SetGame(KeyedLine.Written("Two Towns"), [], [new LobbySeat(Red, "Red", SeatKind.Remote, null, KeyedLine.Written(""))]);
        var clients = Enumerable.Range(0, NetLimits.MaxWaitingForColour + 2).Select(i => JoinLobby(lobby, $"P{i}")).ToList();

        Assert.Equal("P0", lobby.PlayerAt(Red));
        Assert.Equal(NetLimits.MaxWaitingForColour, lobby.Lobby.Waiting.Count);
        Assert.All(clients.Take(NetLimits.MaxWaitingForColour + 1), c => Assert.Null(c.Failure));
        Assert.Contains($"No colour is open and {NetLimits.MaxWaitingForColour} players already wait", clients[^1].Failure);

        static GameClient JoinLobby(LobbyHost lobby, string name)
        {
            var (hostEnd, clientEnd) = LoopbackConnection.Pair();
            lobby.Accept(hostEnd);
            var client = new GameClient(clientEnd);
            client.Join(name);
            lobby.Poll();
            client.Poll();
            return client;
        }
    }

    [Fact]
    public void TheRecordInterval_IsTheColours_SoJoiningAgainDoesNotStartItOver()
    {
        var (_, host, _) = HostGame();
        var (bobEnd, bob) = Connect(host);
        bob.Join("Bob");
        Pump(host, bob);
        Assert.Null(Ask(host, bob).Error);

        bobEnd.Close(KeyedLine.Written("Gone."));
        host.Poll();
        var again = Join(host);

        var (record, error) = Ask(host, again);
        Assert.Null(record);
        Assert.Contains("wait 5 seconds between saves", error);
    }

    [Fact]
    public void AClient_GetsTheGamesRecord_AtMostOnceInTheRecordInterval()
    {
        var (_, host, time) = HostGame();
        var bob = Join(host);

        Assert.Null(Ask(host, bob).Error);

        time.Advance(NetLimits.RecordInterval - TimeSpan.FromSeconds(1));
        var (record, error) = Ask(host, bob);
        Assert.Null(record);
        Assert.Contains("wait 5 seconds between saves", error);

        time.Advance(TimeSpan.FromSeconds(1));
        Assert.Null(Ask(host, bob).Error);
    }

    [Fact]
    public void TheLobby_TurnsAwayALinkThatDoesNotJoin_AndTooManyWaiting()
    {
        var time = new ManualTime();
        using var lobby = new LobbyHost("Ann", ContentCatalogs.Default) { Time = time };
        lobby.SetGame(KeyedLine.Written("Two Towns"), [], [new LobbySeat(Red, "Red", SeatKind.Remote, null, KeyedLine.Written(""))]);
        var waiting = Enumerable.Range(0, NetLimits.MaxUnjoined).Select(_ => LoopbackConnection.Pair()).ToList();
        foreach (var (hostEnd, _) in waiting)
        {
            lobby.Accept(hostEnd);
        }

        var (late, _) = LoopbackConnection.Pair();
        lobby.Accept(late);
        Assert.True(late.IsClosed);

        var bob = new GameClient(waiting[0].Client);
        bob.Join("Bob");
        lobby.Poll();
        time.Advance(NetLimits.JoinTimeout + TimeSpan.FromSeconds(1));
        lobby.Poll();

        Assert.False(waiting[0].Host.IsClosed);
        Assert.All(waiting.Skip(1), w => Assert.True(w.Host.IsClosed));
        Assert.Equal("Bob", lobby.PlayerAt(Red));
    }

    [Fact]
    public void AJoinWithoutAName_SeatsAPlayer_WhoseColourIsTakenAfterwards()
    {
        var (_, host, _) = HostGame();
        var (hostEnd, _) = LoopbackConnection.Pair();
        var nameless = new InjectingConnection(hostEnd);
        host.Accept(nameless);
        nameless.Inject(new JoinRequest(NetSerializer.ProtocolVersion, null!, null, NetSerializer.Schema, ContentDigest.Of(ContentCatalogs.Default)));
        host.Poll();

        Assert.Equal("Player", host.PlayerAt(Red));
        var (_, carol) = Connect(host);
        carol.Join("Carol");
        Pump(host, carol);
        Assert.Contains("Every colour of this game is taken", carol.Failure);
    }

    [Theory]
    [InlineData("""{"type":"join","protocol":7,"name":null}""")]
    [InlineData("""{"type":"command","sequence":1,"command":null}""")]
    [InlineData("""{"type":"command","sequence":1}""")]
    [InlineData("""{"type":"say","text":null}""")]
    [InlineData("""{"type":"takeSeat"}""")]
    public void AMessageWithoutWhatItMustHold_CannotBeRead(string json)
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => NetSerializer.Deserialize(System.Text.Encoding.UTF8.GetBytes(json), fromClient: true));
    }

    [Fact]
    public void AClient_ReadsWhatItsHostSends_AsLenientlyAsAMapFile()
    {
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();

        hostEnd.Send(new ChatLine(null!, "hello")); // a name a leniently read map file left out, say

        Assert.True(clientEnd.TryReceive(out var message));
        Assert.Equal("hello", Assert.IsType<ChatLine>(message).Text);
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => clientEnd.Send(new ChatSay(null!)));
    }

    [Fact]
    public void AMessageTheHostFailsOn_ClosesThatLinkOnly_AndThePollGoesOn()
    {
        var (_, host, _) = HostGame();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        var bad = new InjectingConnection(hostEnd);
        host.Accept(bad);
        var bob = new GameClient(clientEnd);
        bob.Join("Bob");
        Pump(host, bob);
        Assert.Equal("Bob", host.PlayerAt(Red));
        var left = new List<string>();
        host.Left += (_, name, why) => left.Add($"{name}: {why}");

        var (_, carol) = Connect(host);
        carol.Join("Carol");
        bad.Inject(new SendCommand(1, null!)); // past any check of the message: what the host does with it fails

        host.Poll();

        Assert.True(hostEnd.IsClosed);
        Assert.Contains("Bob: The host could not handle SendCommand", Assert.Single(left));
        Assert.Equal("Carol", host.PlayerAt(Red)); // the next link's join, in the same poll, takes the colour Bob left
    }

    [Fact]
    public void AFailureInsideTheRules_IsNotBlamedOnTheClient_ButGoesOnUp()
    {
        var (session, host, _) = HostGame();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        var bad = new InjectingConnection(hostEnd);
        host.Accept(bad);
        var bob = new GameClient(clientEnd);
        bob.Join("Bob");
        Pump(host, bob);
        Assert.Equal("Bob", host.PlayerAt(Red));
        while (!session.State.IsTurnOf(Red))
        {
            host.ExecuteAsHost(new EndTurnCommand(session.State.CurrentPlayer.Id)).ThrowIfRejected();
        }

        session.Events.Subscribe<EternalWars.Core.Domain.Events.TurnEnded>(_ => throw new InvalidOperationException("a rule's bug"));

        bad.Inject(new SendCommand(1, new EndTurnCommand(Red)));

        var e = Assert.Throws<InvalidOperationException>(host.Poll);
        Assert.Equal("a rule's bug", e.Message);
        Assert.False(hostEnd.IsClosed);
    }

    [Fact]
    public void OverTcp_AHostsMessageFromAClient_ClosesItsLink_BeforeItsBodyIsRead()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var raw = new TcpClient("127.0.0.1", listener.Port);
        var accepted = Accept(listener);

        // A host's message whose body is not even JSON: the link closes on its name, never reading the rest.
        Frame(raw, """{"type":"record","request":1,"record":{"this is":not json at all"""u8);

        Until(() => accepted.IsClosed);
        Assert.Contains("A host's message (record) came from a client", accepted.CloseReason?.Text);
        Assert.False(accepted.TryReceive(out _));
    }

    [Fact]
    public void EachSide_ReadsOnlyTheOtherSidesMessages()
    {
        var fromClient = NetSerializer.Serialize(new ChatSay("hi"));
        var fromHost = NetSerializer.Serialize(new ChatLine("Ann", "hi"));

        Assert.IsType<ChatSay>(NetSerializer.Deserialize(fromClient, fromClient: true));
        Assert.IsType<ChatLine>(NetSerializer.Deserialize(fromHost, fromClient: false));
        Assert.Contains("A host's message (chat) came from a client",
            Assert.ThrowsAny<System.Text.Json.JsonException>(() => NetSerializer.Deserialize(fromHost, fromClient: true)).Message);
        Assert.Contains("A client's message (say) came from the host",
            Assert.ThrowsAny<System.Text.Json.JsonException>(() => NetSerializer.Deserialize(fromClient, fromClient: false)).Message);

        // The name need not come first in JSON written by hand: the message is still refused, by the list it is read with.
        Assert.ThrowsAny<System.Text.Json.JsonException>(
            () => NetSerializer.Deserialize("""{"request":1,"type":"record"}"""u8, fromClient: true));
    }

    [Fact]
    public void DisposingTheListener_ClosesPendingLinks_ButLeavesHandedOffLinksOpen()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true, maxPending: 1);
        using var host = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
        using var accepted = Accept(listener);
        using var first = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
        using var second = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
        Until(() => first.IsClosed || second.IsClosed); // the refusal proves the other link is queued

        listener.Dispose();

        Until(() => first.IsClosed && second.IsClosed);
        Assert.False(listener.TryAccept(out _));
        Assert.False(accepted.IsClosed);
        Assert.False(host.IsClosed);
    }

    [Fact]
    public void OverTcp_LinksBeyondThePendingCap_AreTurnedAwayAtOnce_UntilTheHostTakesTheOthers()
    {
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true, maxPending: 2);
        var clients = Enumerable.Range(0, 3).Select(_ => TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5))).ToList();
        try
        {
            Until(() => clients.Any(c => c.IsClosed));
            var refused = Assert.Single(clients, c => c.IsClosed);
            NetMessage? why = null;
            Until(() => refused.TryReceive(out why));
            Assert.Contains("Too many players are joining", Assert.IsType<JoinRefused>(why).Reason);

            var taken = new List<INetConnection>();
            while (listener.TryAccept(out var link))
            {
                taken.Add(link);
            }

            Assert.Equal(2, taken.Count);

            // Taken, they leave room for the next.
            using var next = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
            var accepted = Accept(listener);
            Assert.False(accepted.IsClosed);
            Assert.False(next.IsClosed);
        }
        finally
        {
            clients.ForEach(c => c.Dispose());
        }
    }

    public static TheoryData<string, string?> MalformedChanges => new()
    {
        { "hero", "[1, 2]" }, // an array where a hero belongs
        { "game", null }, // no game
        { "object", """{"$t":"EternalWars.Core.Domain.Objects.Mine","$v":5}""" }, // a number where a mine belongs
        { "player", "\"Ann\"" }, // a string where a player belongs
        { "memory", """{"$ref":99}""" }, // a reference to nothing
        { "hero", """{"Level":"high"}""" }, // a string where a number belongs (the hero's level, under its field's name)
    };

    [Theory]
    [MemberData(nameof(MalformedChanges))]
    public void AMalformedUpdate_DropsTheClientsLink_WithoutThrowingOutOfItsPoll(string kind, string? value)
    {
        var (link, bob) = JoinedThroughInjection();
        var dropped = new List<string>();
        bob.Disconnected += dropped.Add;

        link.Inject(new ViewUpdate(
            link.LastUpdate + 1, [new ViewChange(kind, 0, value is null ? null : System.Text.Json.Nodes.JsonNode.Parse(value))], [], null, []));
        bob.Poll();
        bob.Poll();

        Assert.Contains("could not follow the host's update", Assert.Single(dropped));
        Assert.True(link.IsClosed);
        Assert.False(bob.Route(new EndTurnCommand(Red))!.IsAccepted);
    }

    [Fact]
    public void TwoViewsFailingOnAnUpdate_DropTheClientsLink_WithoutThrowingOutOfItsPoll()
    {
        var (link, bob) = JoinedThroughInjection();
        bob.Session!.Events.Subscribe<IEvent>(_ => throw new InvalidOperationException("one view"));
        bob.Session.Events.Subscribe<IEvent>(_ => throw new InvalidOperationException("another view"));
        var day = new StateCodec(bob.Session.State).Write<IEvent>(new EternalWars.Core.Domain.Events.DayStarted(new GameDate(2)))!;

        link.Inject(new ViewUpdate(link.LastUpdate + 1, [], [], null, [day]));
        bob.Poll();

        Assert.Contains("could not follow the host's update", bob.Failure);
        Assert.Contains("one view", bob.Failure);
        Assert.True(link.IsClosed);
    }

    [Fact]
    public void AnUpdateWithoutItsLists_OrWithAnEventThatDoesNotRead_DropsTheClientsLink_BeforeAnyEventIsPublished()
    {
        var (link, bob) = JoinedThroughInjection();
        var heard = 0;
        bob.Session!.Events.Subscribe<IEvent>(_ => heard++);
        var good = new StateCodec(bob.Session.State).Write<IEvent>(new EternalWars.Core.Domain.Events.DayStarted(new GameDate(2)))!;

        link.Inject(new ViewUpdate(link.LastUpdate + 1, [], [], null,
            [good, System.Text.Json.Nodes.JsonNode.Parse("""{"$t":"EternalWars.Core.Domain.Events.HeroMoved","$v":[1]}""")!]));
        bob.Poll();

        Assert.Contains("could not follow the host's update", bob.Failure);
        Assert.Equal(0, heard);

        var (other, carol) = JoinedThroughInjection();
        other.Inject(new ViewUpdate(other.LastUpdate + 1, null!, [], null, []));
        carol.Poll();
        Assert.Contains("without its changes", carol.Failure);
    }

    /// <summary>
    /// An event's line may hold another (ADR-756). One that holds itself, or lines that each write the one before twice, no memory can hold
    /// written out: the link is dropped before a view that would show the event hears of it.
    /// </summary>
    [Fact]
    public void AnEventWhoseLineHasNoEnd_DropsTheClientsLink_BeforeAnyEventIsPublished()
    {
        const string AroundIt = """{"$ref":1}"""; // the event is the first object of the message, its reason the second
        Assert.Equal(["Red is lost. The prisoner stays."], Heard("""{"Key":"common.as-written","Arguments":[{"Name":"text","Text":"Red is lost.","Number":null,"Line":null}],"Count":null,"InSentence":false}"""));
        Assert.Empty(Heard(AroundIt));
        Assert.Empty(Heard(Doubling(16, at: 4)));

        static List<string> Heard(string innerLine)
        {
            var (link, bob) = JoinedThroughInjection();
            var heard = new List<string>();
            bob.Session!.Events.Subscribe<PlayerDefeated>(e => heard.Add(e.Reason.Text));
            var defeat = new StateCodec(bob.Session.State).Write<IEvent>(
                new PlayerDefeated(Blue, KeyedLine.Of("refusal.prison.limit", ("why", KeyedLine.Of("refusal.town-gate.no-town")))))!;
            defeat["$v"]!["Reason"]!["Arguments"]![0]!["Line"] = System.Text.Json.Nodes.JsonNode.Parse(innerLine);

            link.Inject(new ViewUpdate(link.LastUpdate + 1, [], [], null, [defeat]));
            bob.Poll();

            Assert.Equal(heard.Count == 0, bob.Failure?.Contains("whose lines cannot be written out", StringComparison.Ordinal) == true);
            Assert.Equal(heard.Count == 0, link.IsClosed);
            return heard;
        }

        // A tile of two such lines, the second by a reference to the first: the object the client reads as its number `at + 3`.
        static string Doubling(int lines, int at) => lines == 0
            ? """{"Key":"common.as-written","Arguments":[{"Name":"text","Text":"laughter","Number":null,"Line":null}],"Count":null,"InSentence":false}"""
            : $$$"""{"Key":"common.position","Arguments":[{"Name":"x","Text":null,"Number":null,"Line":{{{Doubling(lines - 1, at + 3)}}}},{"Name":"y","Text":null,"Number":null,"Line":{"$ref":{{{at + 3}}}}}],"Count":null,"InSentence":false}""";
    }

    /// <summary>
    /// The lines of a message share one allowance (ADR-756): each of a hostile host's could be small enough, and all of them together still stop
    /// the client that measures them. The update's third event says as much as the first two.
    /// </summary>
    [Fact]
    public void TheLinesOfAMessage_ShareOneAllowance()
    {
        var story = KeyedLine.Written(new string('x', 100_000));
        var waiting = new InjectingConnection(LoopbackConnection.Pair().Client);
        using var carol = new GameClient(waiting);
        waiting.Inject(new LobbyUpdate(new LobbyState("Ann", story, [story, story], [new(Red, "Red", SeatKind.Remote, "Carol", story)], []), Red));
        carol.Poll();
        Assert.Equal((story, 1, ""), (carol.Lobby!.Game, carol.Lobby.Settings.Count, Assert.Single(carol.Lobby.Seats).Details.Text));

        var (link, bob) = JoinedThroughInjection();
        link.Inject(new GamePaused(story) { Waiting = [new PausedPlayer(Red, "Red", story), new PausedPlayer(Blue, "Blue", story)] });
        bob.Poll();
        Assert.Equal([story, story, KeyedLine.Of("refusal.lan.paused")], bob.PausedWaiting.Select(w => w.Reason).Prepend(bob.Paused!));

        var defeat = new StateCodec(bob.Session!.State).Write<IEvent>(new PlayerDefeated(Blue, story))!;
        link.Inject(new ViewUpdate(link.LastUpdate + 1, [], [], null, [defeat, defeat]));
        bob.Poll();
        Assert.Null(bob.Failure);
        link.Inject(new ViewUpdate(link.LastUpdate + 2, [], [], null, [defeat, defeat, defeat]));
        bob.Poll();
        Assert.Contains("whose lines cannot be written out", bob.Failure, StringComparison.Ordinal);
    }

    /// <summary>A line met again in a piece travels once, and each place still shows it: a short question could take all memory to show.</summary>
    [Fact]
    public void ALineMetAgainInAPiece_CountsAtEveryPlace()
    {
        var codec = new StateCodec(Create("..A.."));
        var story = KeyedLine.Written(new string('x', 100_000));

        Assert.Equal([story, story], Assert.IsType<MapEventDecision>(codec.Read<PendingDecision>(Asked(story, story))).Lines);

        var short3 = Asked(story, story, story);
        Assert.InRange(short3.ToJsonString().Length, 100_000, 110_000);
        Assert.Throws<InvalidDataException>(() => codec.Read<PendingDecision>(short3));

        System.Text.Json.Nodes.JsonNode Asked(params KeyedLine[] lines) =>
            codec.Write<PendingDecision>(new MapEventDecision(new HeroId(1), "fair", "The fair is in town.", lines, []))!;
    }

    /// <summary>What a host left out of a message, or says with a line of another version, does not stop the client's screens.</summary>
    [Fact]
    public void ARefusalOrAPause_ThisComputerCannotWriteOut_SaysSomethingPlainer()
    {
        var (link, bob) = JoinedThroughInjection();
        var refusals = new List<string>();
        bob.CommandRefused += refusals.Add;
        var unknown = new KeyedLine("refusal.of-another-build", []);

        link.Inject(new CommandRefused(1, unknown));
        link.Inject(new CommandRefused(2, null!));
        link.Inject(new GamePaused(unknown) { Waiting = [null!, new PausedPlayer(Blue, "Blue", unknown)] });
        bob.Poll();

        Assert.Equal(["The host refused the command.", "The host refused the command."], refusals);
        Assert.Equal("The game is paused.", bob.Paused?.Text);
        Assert.Equal((Blue, "The game is paused."), Assert.Single(bob.PausedWaiting.Select(w => (w.Seat, w.Reason.Text))));
        Assert.Null(bob.Failure);
    }

    /// <summary>The same in a lobby: a line this computer cannot write out is left out, a seat the host gave nothing for too, and the rest shows.</summary>
    [Fact]
    public void ALobbyWithLinesThisComputerLacks_StillShows()
    {
        var link = new InjectingConnection(LoopbackConnection.Pair().Client);
        using var bob = new GameClient(link);
        var green = new PlayerId(2);
        var unknown = new KeyedLine("lan.of-another-build", []);
        var fog = KeyedLine.Of("lan.fog", ("fog", KeyedLine.Of("setup.fog.refog")));
        var seats = new LobbySeat[] { new(Red, "Red", SeatKind.Remote, "Bob", unknown), null!, new(green, "Green", SeatKind.Computer, null, null!) };

        link.Inject(new LobbyUpdate(new LobbyState("Ann", unknown, [unknown, null!, fog], seats, []), Red));
        bob.Poll();

        Assert.Null(bob.Failure);
        Assert.Equal("", bob.Lobby!.Game.Text);
        Assert.Equal(["Fog of war: Refog"], bob.Lobby.Settings.Select(s => s.Text));
        Assert.Equal([Red, green], bob.Lobby.Seats.Select(s => s.Id));
        Assert.All(bob.Lobby.Seats, s => Assert.Equal("", s.Details.Text));
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.16.0.9", true)]
    [InlineData("172.31.255.1", true)]
    [InlineData("192.168.1.20", true)]
    [InlineData("169.254.7.7", true)]
    [InlineData("fe80::1", true)]
    [InlineData("::ffff:192.168.1.20", true)]
    [InlineData("8.8.8.8", false)]
    [InlineData("172.32.0.1", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("2001:db8::1", false)]
    public void TheAnnouncer_AnswersTheProbe_OnlyFromThisComputerOrALocalNetwork(string from, bool answers)
    {
        Assert.Equal(answers, LanAnnouncer.Answers(LanAnnouncer.Probe, IPAddress.Parse(from)));
    }

    [Theory]
    [InlineData("EternalWars?!")]
    [InlineData("EternalWars")]
    [InlineData("eternalwars?")]
    [InlineData("")]
    public void TheAnnouncer_AnswersNothingButTheProbe(string datagram)
    {
        Assert.False(LanAnnouncer.Answers(System.Text.Encoding.UTF8.GetBytes(datagram), IPAddress.Loopback));
    }

    [Fact]
    public void OverUdp_TheAnnouncer_LeavesAProbeOfAnotherShapeUnanswered()
    {
        using var announcer = new LanAnnouncer(new LanGameInfo(NetSerializer.ProtocolVersion, "Ann", "Two Towns", 1, 47_999, false), port: 0);
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var to = new IPEndPoint(IPAddress.Loopback, announcer.Port);

        // The announcer processes the loopback datagrams serially. The valid reply is our barrier.
        using var malformed = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        malformed.Send("EternalWars?!"u8.ToArray(), to);
        udp.Send(LanAnnouncer.Probe, to);

        IPEndPoint? from = null;
        Until(() => udp.Available > 0);
        var answer = udp.Receive(ref from);
        Assert.Equal("Ann", System.Text.Json.JsonSerializer.Deserialize<LanGameInfo>(answer)!.Host);
        Assert.Equal(0, malformed.Available);
    }

    [Fact]
    public void TheBrowser_KeepsAnswersFromLocalNetworksOnly_TheirNamesCut()
    {
        using var browser = new LanBrowser(port: 0);
        var info = new LanGameInfo(NetSerializer.ProtocolVersion, new string('A', 5000), new string('G', 5000), 1, 47_820, false);
        var datagram = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(info);

        browser.Take(datagram, new IPEndPoint(IPAddress.Parse("8.8.8.8"), LanAnnouncer.DefaultPort));
        Assert.False(browser.Poll());

        browser.Take(datagram, new IPEndPoint(IPAddress.Parse("192.168.1.20"), LanAnnouncer.DefaultPort));
        Assert.True(browser.Poll());
        var game = Assert.Single(browser.Games);
        Assert.Equal(NetLimits.MaxDiscoveryText, game.Info.Host.Length);
        Assert.Equal(NetLimits.MaxDiscoveryText, game.Info.Game.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheBrowser_DoesNotMergeDistinctHostsWithMatchingNamesAndPorts(bool localFirst)
    {
        var localAddress = IPAddress.Parse("192.168.1.20");
        using var browser = new LanBrowser(port: 0, [localAddress]);
        var answer = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
            new LanGameInfo(NetSerializer.ProtocolVersion, "Ann", "Two Towns", 1, 47_820, false));
        var local = new IPEndPoint(localAddress, LanAnnouncer.DefaultPort);
        var remote = new IPEndPoint(IPAddress.Parse("192.168.1.21"), LanAnnouncer.DefaultPort);

        browser.Take(answer, localFirst ? local : remote);
        browser.Take(answer, localFirst ? remote : local);

        Assert.True(browser.Poll());
        Assert.Equal(2, browser.Games.Count);
        Assert.Contains(browser.Games, game => game.Address == "192.168.1.20:47820");
        Assert.Contains(browser.Games, game => game.Address == "192.168.1.21:47820");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheBrowser_PrefersTheLocalNetworkAddressOverLoopback(bool networkFirst)
    {
        var localAddress = IPAddress.Parse("192.168.1.20");
        using var browser = new LanBrowser(port: 0, [localAddress]);
        var answer = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
            new LanGameInfo(NetSerializer.ProtocolVersion, "Ann", "Two Towns", 1, 47_820, false));
        var loopback = new IPEndPoint(IPAddress.Loopback, LanAnnouncer.DefaultPort);
        var network = new IPEndPoint(localAddress, LanAnnouncer.DefaultPort);

        browser.Take(answer, networkFirst ? network : loopback);
        browser.Take(answer, networkFirst ? loopback : network);

        Assert.True(browser.Poll());
        var game = Assert.Single(browser.Games);
        Assert.Equal("192.168.1.20:47820", game.Address);
    }

    [Fact]
    public void TheBrowser_CollapsesMultipleLocalInterfacesWithoutAddressChurn()
    {
        var firstAddress = IPAddress.Parse("192.168.1.20");
        var secondAddress = IPAddress.Parse("192.168.1.21");
        using var browser = new LanBrowser(port: 0, [firstAddress, secondAddress]);
        var answer = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(
            new LanGameInfo(NetSerializer.ProtocolVersion, "Ann", "Two Towns", 1, 47_820, false));

        browser.Take(answer, new IPEndPoint(firstAddress, LanAnnouncer.DefaultPort));
        Assert.True(browser.Poll());
        browser.Take(answer, new IPEndPoint(secondAddress, LanAnnouncer.DefaultPort));
        Assert.False(browser.Poll());
        browser.Take(answer, new IPEndPoint(IPAddress.Loopback, LanAnnouncer.DefaultPort));
        Assert.False(browser.Poll());

        var game = Assert.Single(browser.Games);
        Assert.Equal("192.168.1.20:47820", game.Address);
    }

    [Fact]
    public void TheBrowser_KeepsABoundedNumberOfAnswersWaiting_AndOfGames()
    {
        using var browser = new LanBrowser(port: 0);
        for (var i = 0; i < NetLimits.MaxAnswersWaiting + 10; i++)
        {
            browser.Take(Answer(1000 + i), new IPEndPoint(IPAddress.Parse("10.0.0.2"), LanAnnouncer.DefaultPort));
        }

        Assert.Equal(NetLimits.MaxAnswersWaiting, browser.AnswersWaiting);
        browser.Poll();

        for (var i = 0; i < 10; i++)
        {
            browser.Take(Answer(5000 + i), new IPEndPoint(IPAddress.Parse("10.0.0.3"), LanAnnouncer.DefaultPort));
        }

        browser.Poll();
        Assert.Equal(NetLimits.MaxGamesFound, browser.Games.Count);
        Assert.DoesNotContain(browser.Games, g => g.Address.StartsWith("10.0.0.3", StringComparison.Ordinal));

        static byte[] Answer(int port) =>
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new LanGameInfo(NetSerializer.ProtocolVersion, "Ann", "Two Towns", 1, port, false));
    }

    /// <summary>A client joined to a host's game whose link the test can hand messages into, as if the host had sent them.</summary>
    private static (InjectingConnection Link, GameClient Client) JoinedThroughInjection()
    {
        var (_, host, _) = HostGame();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var link = new InjectingConnection(clientEnd);
        var client = new GameClient(link);
        client.Join("Bob");
        Pump(host, client);
        Assert.NotNull(client.Session);
        return (link, client);
    }

    private static (GameSession Session, GameHost Host, ManualTime Time) HostGame()
    {
        var state = Create("..A.B..");
        var initial = MapConverter.ToDocument(state);
        var session = new GameSession(state);
        session.Start();
        var time = new ManualTime();
        var host = new GameHost(session, [Red]) { Time = time, AllowLiveClientSaves = true, RecordOf = name => GameReplay.Record(initial, session, name) };
        return (session, host, time);
    }

    private static (LoopbackConnection HostEnd, GameClient Client) Connect(GameHost host)
    {
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        return (hostEnd, new GameClient(clientEnd));
    }

    private static GameClient Join(GameHost host)
    {
        var (_, client) = Connect(host);
        client.Join("Bob");
        Pump(host, client);
        Assert.True(client.Failure is null, client.Failure);
        return client;
    }

    private static (GameRecordDocument? Record, string? Error) Ask(GameHost host, GameClient client)
    {
        (GameRecordDocument? Record, string? Error) answer = default;
        var answered = false;
        client.RequestRecord(null, (r, e) => (answer, answered) = ((r, e), true));
        Pump(host, client);
        Assert.True(answered);
        return answer;
    }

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

    private static INetConnection Accept(TcpGameListener listener)
    {
        INetConnection? accepted = null;
        Until(() => listener.TryAccept(out accepted));
        return accepted!;
    }

    private static void Frame(TcpClient client, ReadOnlySpan<byte> body)
    {
        // One write a message, sent at once: small writes held back for acknowledgements would take seconds.
        client.NoDelay = true;
        var frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, body.Length);
        body.CopyTo(frame.AsSpan(4));
        client.GetStream().Write(frame);
    }

    private static void Until(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(30)), "No network progress before the test watchdog expired.");

    /// <summary>One writer schedules one deadline at a time. Tests expire it only after reaching the intended operation.</summary>
    private sealed class LinkClock : TimeProvider
    {
        private sealed class Deadline(TimerCallback callback, object? state, TimeSpan due) : ITimer
        {
            private int _done;
            public TimeSpan Due => due;
            public bool Live => Volatile.Read(ref _done) == 0;
            public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
            public void Dispose() => Interlocked.Exchange(ref _done, 1);
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }

            public bool Fire()
            {
                if (Interlocked.Exchange(ref _done, 1) != 0)
                {
                    return false;
                }

                callback(state);
                return true;
            }
        }

        private Deadline? _active;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Deadline(callback, state, dueTime);
            Volatile.Write(ref _active, timer);
            return timer;
        }

        public void Expire(TimeSpan due) =>
            Until(() => Volatile.Read(ref _active) is { Live: true } timer && timer.Due == due && timer.Fire());
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }

    /// <summary>An end of a link whose next messages the test hands in as they are, read by no serializer.</summary>
    private sealed class InjectingConnection(LoopbackConnection inner) : INetConnection
    {
        private readonly Queue<NetMessage> _injected = new();

        /// <summary>The number of the last view update the other side sent (a client's end).</summary>
        public int LastUpdate { get; private set; }

        public string Remote => inner.Remote;

        public bool IsClosed => inner.IsClosed;

        public KeyedLine? CloseReason => inner.CloseReason;

        public void Inject(NetMessage message) => _injected.Enqueue(message);

        public void Send(NetMessage message) => inner.Send(message);

        public bool TryReceive(out NetMessage message)
        {
            if (_injected.TryDequeue(out message!))
            {
                return true;
            }

            if (!inner.TryReceive(out message))
            {
                return false;
            }

            LastUpdate = message is ViewUpdate update ? update.Sequence : LastUpdate;
            return true;
        }

        public void Close(KeyedLine reason) => inner.Close(reason);

        public void Dispose() => inner.Dispose();
    }
}
