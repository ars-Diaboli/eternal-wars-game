using System.Reflection;
using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// What the LAN code may do to a game (ADR-218): it sees the Domain's public surface only, a client changes its view through the session's
/// <see cref="IViewSink"/>, and a host and a client play together only when their views carry the same fields (<see cref="NetSerializer.Schema"/>)
/// and they play with the same tables (<see cref="ContentDigest"/>, ADR-780).
/// </summary>
public class NetworkAccessTests
{
    [Fact]
    public void EveryEventAndCommandHasAnExplicitContract()
    {
        var types = typeof(GameState).Assembly.GetTypes().Where(t => !t.IsAbstract &&
            (typeof(IEvent).IsAssignableFrom(t) || typeof(EternalWars.Core.Domain.Commands.GameCommand).IsAssignableFrom(t)));
        foreach (var type in types)
        {
            Assert.True(ViewFields.Projected(type), type.FullName);
        }

        Assert.DoesNotContain("BackingField", StateCodec.SchemaText(), StringComparison.Ordinal);
    }

    [Fact]
    public void ViewsRejectUnlistedPayloadsAndMissingOrUnexpectedMembers()
    {
        var state = Create("A..B");
        var codec = new StateCodec(state);
        Assert.Throws<InvalidDataException>(() => codec.Write(new GameSession(state)));
        var node = codec.Write(GameOptions.Default)!.AsObject();
        node.Remove("Seed");
        Assert.Throws<InvalidDataException>(() => codec.Read<GameOptions>(node));
        node["Private"] = 1;
        Assert.Throws<InvalidDataException>(() => codec.Read<GameOptions>(node));
    }

    [Fact]
    public void TheDomain_ShowsItsInternals_OnlyToTheTests()
    {
        var friends = typeof(GameState).Assembly.GetCustomAttributes<InternalsVisibleToAttribute>().Select(a => a.AssemblyName);

        Assert.Equal(["EternalWars.Core.Tests"], friends);
    }

    [Fact]
    public void OnlyASessionThatFollowsTheHost_HasAViewSink()
    {
        Assert.Null(new GameSession(Create("A...B")).ViewSink);
        Assert.NotNull(GameSession.FollowingHost(Create("A...B"), new EventBus()).ViewSink);
    }

    [Fact]
    public void TheSchema_ListsAnEnumsNamesAndNumbers_AsTheCodecSendsAnEnumAsItsNumber()
    {
        var line = SchemaLineOf(typeof(EternalWars.Core.Domain.Artifacts.ArtifactSlot));
        var expected = string.Concat(Enum.GetValues<EternalWars.Core.Domain.Artifacts.ArtifactSlot>().Select(v => $"{v}={(long)v};"));

        Assert.Equal($"{typeof(EternalWars.Core.Domain.Artifacts.ArtifactSlot).FullName}{{{expected}}}", line);
        Assert.DoesNotContain("value__", StateCodec.SchemaText(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSchema_LeavesOutTheRuntimesFields_NamingTheFirstBaseTypeOutsideTheDomainInstead()
    {
        // ActiveSpellList is a Collection<ActiveSpell>, CommandRefusedException an InvalidOperationException: what those keep inside is the
        // runtime's and differs between its versions, so two computers on different runtimes would not agree on the hash.
        var spells = SchemaLineOf(typeof(GameState).Assembly.GetType("EternalWars.Core.Domain.Battles.ActiveSpellList")!);
        var refused = SchemaLineOf(typeof(EternalWars.Core.Domain.Commands.CommandRefusedException));

        Assert.EndsWith(";:System.Collections.ObjectModel.Collection`1[EternalWars.Core.Domain.Battles.ActiveSpell]}", spells);
        Assert.DoesNotContain("items:", spells, StringComparison.Ordinal);
        // Its one field of its own (ADR-525), then the base type by name.
        Assert.Matches(@"CommandRefusedException\{[^;{}]*ChangesNothing[^;{}]*:System\.Boolean;:System\.InvalidOperationException\}$", refused);
    }

    private static string SchemaLineOf(Type type) =>
        StateCodec.SchemaText().Split('\n').Single(l => l.StartsWith(type.FullName + "{", StringComparison.Ordinal));

    [Fact]
    public void TheSchema_IsOneShortHash_ThatTheClientSendsWhenItJoins()
    {
        Assert.Matches("^[0-9A-F]{16}$", NetSerializer.Schema);
        Assert.Equal(NetSerializer.Schema, StateCodec.SchemaHash);

        var (session, host) = Hosted();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob");
        for (var i = 0; i < 4; i++)
        {
            host.Poll();
            client.Poll();
        }

        Assert.Null(client.Failure);
        Assert.NotNull(client.Session);
        Assert.Same(session, host.Session);
    }

    [Theory]
    [InlineData("0000000000000000")]
    [InlineData(null)]
    public void AClientWhosePiecesDiffer_IsTurnedAway_EvenOnTheSameProtocol(string? schema)
    {
        var (_, host) = Hosted();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);

        clientEnd.Send(new JoinRequest(NetSerializer.ProtocolVersion, "Other", Schema: schema));
        host.Poll();

        Assert.True(clientEnd.TryReceive(out var answer));
        Assert.StartsWith("The host's game keeps its pieces differently", Assert.IsType<JoinRefused>(answer).Reason);
    }

    [Fact]
    public void AClientWithOtherPrices_IsTurnedAway_FromARunningGame_AndFromTheLobby()
    {
        var (_, host) = Hosted();
        var fromGame = JoinWith(DearerTavern(), host.Accept, host.Poll);

        Assert.Null(fromGame.Session);
        Assert.StartsWith("The host's game has other content tables, such as prices or creatures", fromGame.Failure);
        Assert.Contains(ContentDigest.Of(ContentCatalogs.Default), fromGame.Failure);
        Assert.Contains(ContentDigest.Of(DearerTavern()), fromGame.Failure);
        Assert.Null(host.PlayerAt(Red));

        using var lobby = OpenLobby(ContentCatalogs.Default);
        var fromLobby = JoinWith(DearerTavern(), lobby.Accept, lobby.Poll);

        Assert.Null(fromLobby.Lobby);
        Assert.Equal(fromGame.Failure, fromLobby.Failure);
        Assert.Null(lobby.PlayerAt(Red));
    }

    [Fact]
    public void AHostWithATableOfItsOwn_TakesOnlyClientsWithTheSameOne()
    {
        using var lobby = OpenLobby(DearerTavern());
        Assert.StartsWith("The host's game has other content tables", JoinWith(null, lobby.Accept, lobby.Poll).Failure);
        var bob = JoinWith(DearerTavern(), lobby.Accept, lobby.Poll);
        Assert.Null(bob.Failure);
        Assert.Equal(Red, bob.LobbySeat);

        var map = Create("A...B");
        var session = new GameSession(new GameState(map.Map, map.Players, map.Heroes, content: DearerTavern()));
        session.Start();
        var host = new GameHost(session, [Red]);
        Assert.StartsWith("The host's game has other content tables", JoinWith(null, host.Accept, host.Poll).Failure);
        Assert.NotNull(JoinWith(DearerTavern(), host.Accept, host.Poll).Session);
    }

    /// <summary>The colour's own token does not let another table in: the player restarted the game with a designer's file.</summary>
    [Fact]
    public void ARejoin_WithOtherTables_IsTurnedAway_AndTheColourStaysWithItsPlayer()
    {
        var (_, host) = Hosted();
        var bob = JoinWith(null, host.Accept, host.Poll);
        Assert.NotNull(bob.RejoinToken);

        var again = JoinWith(DearerTavern(), host.Accept, host.Poll, bob.RejoinToken);
        Assert.StartsWith("The host's game has other content tables", again.Failure);
        Assert.Equal("Bob", host.PlayerAt(Red));
        Assert.Null(bob.Failure);

        Assert.NotNull(JoinWith(null, host.Accept, host.Poll, bob.RejoinToken).Session);
    }

    [Fact]
    public void ALobby_StartsOnlyAGameOfItsOwnTables()
    {
        using var lobby = OpenLobby(DearerTavern());
        Assert.Throws<ArgumentException>(() => lobby.StartGame(new GameSession(Create("A...B"))));
    }

    /// <summary>A client of the right protocol and schema that says nothing of its tables.</summary>
    [Fact]
    public void AClientThatNamesNoTables_IsTurnedAway()
    {
        var (_, host) = Hosted();
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);

        clientEnd.Send(new JoinRequest(NetSerializer.ProtocolVersion, "Other", null, NetSerializer.Schema));
        host.Poll();

        Assert.True(clientEnd.TryReceive(out var answer));
        Assert.StartsWith("The host's game has other content tables", Assert.IsType<JoinRefused>(answer).Reason);
    }

    /// <summary>The shipped tables with a tavern that costs 5 gold more; new catalogs each time, as on another computer.</summary>
    private static ContentCatalogs DearerTavern() => new(buildings: new BuildingCatalog(
        BuildingTable.Parse(BuiltInBuildings.EmbeddedTable())
            .Select(l => l.Building == BuiltInBuildings.Tavern ? l with { Cost = l.Cost with { Gold = l.Cost.Gold + 5 } } : l)));

    private static LobbyHost OpenLobby(ContentCatalogs content)
    {
        var lobby = new LobbyHost("Ann", content);
        lobby.SetGame(KeyedLine.Written("Two Towns"), [], [new LobbySeat(Red, "Red", SeatKind.Remote, null, KeyedLine.Written(""))]);
        return lobby;
    }

    private static GameClient JoinWith(ContentCatalogs? content, Action<INetConnection> accept, Action poll, string? rejoinToken = null)
    {
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        accept(hostEnd);
        var client = new GameClient(clientEnd, content);
        client.Join("Bob", rejoinToken: rejoinToken);
        for (var i = 0; i < 4; i++)
        {
            poll();
            client.Poll();
        }

        return client;
    }

    private static (GameSession Session, GameHost Host) Hosted()
    {
        var session = new GameSession(Create("A...B"));
        session.Start();
        return (session, new GameHost(session, [Red]));
    }
}
