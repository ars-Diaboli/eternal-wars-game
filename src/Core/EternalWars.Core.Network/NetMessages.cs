using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Turns;

namespace EternalWars.Core.Network;

/// <summary>What a LAN host and its clients send each other (ADR-192 to ADR-196): one JSON object per message, its kind in <c>"type"</c>.</summary>
public abstract record NetMessage;

/// <summary>Owner's map input for the host's next save. Never broadcasts or moves a hero.</summary>
public sealed record RoutePlanUpdate(HeroRoutePlan Plan) : NetMessage;

/// <summary>A client asks for a seat: the colour <paramref name="Seat"/>, or the first free one when null.</summary>
/// <param name="Protocol">The client's <see cref="NetSerializer.ProtocolVersion"/>; the host refuses another.</param>
/// <param name="Name">The player's name, for the lobby, the chat and the host's messages.</param>
/// <param name="Seat">The colour asked for, or null for any free one.</param>
/// <param name="Schema">
/// The client's <see cref="NetSerializer.Schema"/>, the shape of the game's pieces its views carry; the host refuses another (ADR-218).
/// </param>
/// <param name="Content">
/// The <see cref="ContentDigest"/> of the tables the client plays with (prices, creatures, spells, map objects …); the host refuses another (ADR-780).
/// </param>
public sealed record JoinRequest(int Protocol, string Name, PlayerId? Seat = null, string? Schema = null, string? Content = null) : NetMessage
{
    public string? RejoinToken { get; init; }
}

/// <summary>
/// The host gives the client <paramref name="Seat"/> and what of the game never changes and hides nothing (ADR-193): the ground of the map
/// (terrain, roads, rivers, heights; no object, no hero), the players, the options (the seed left out) and the scenario's rules. Everything
/// else comes in <see cref="ViewUpdate"/>s, the first of which follows at once.
/// </summary>
/// <param name="Seat">The client's colour.</param>
/// <param name="Ground">The map without its objects and heroes.</param>
/// <param name="Players">Every player of the game, in its order.</param>
/// <param name="Options">The game's <c>GameOptions</c> (<see cref="StateCodec"/>), its seed zeroed.</param>
/// <param name="Routes">Only the joining seat's own unfinished routes.</param>
/// <param name="Rules">The scenario's <c>ScenarioRules</c> (<see cref="StateCodec"/>).</param>
public sealed record JoinAccepted(PlayerId Seat, MapDocument Ground, IReadOnlyList<PlayerSeat> Players, JsonNode Options, JsonNode Rules,
    IReadOnlyList<HeroRoutePlan>? Routes = null) : NetMessage
{
    public int TravelVersion { get; init; } = GameStateDigest.CurrentVersion;
    public string? RejoinToken { get; init; }
}

/// <summary>A player of the game as everyone may know it: its colour, name, whether a person plays it and its team.</summary>
public sealed record PlayerSeat(PlayerId Id, string Name, bool IsHuman, TeamId Team);

/// <summary>
/// What changed in the client's view of the game (ADR-193) since the last update, the <paramref name="Sequence"/>-th (from 1): the pieces of
/// the game it may see, the tiles it explored, the tiles in its sight, and the events it may see, in the order they happened.
/// </summary>
/// <param name="Sequence">The update's number; the client follows them one by one.</param>
/// <param name="Changes">Pieces of the view put in place or taken away, in order.</param>
/// <param name="Explored">Tiles newly explored.</param>
/// <param name="Sight">Initial sight under refog. Later updates use the viewer's ordered SightChanged events.</param>
/// <param name="Events">The events (<see cref="StateCodec"/>, each with its type), to publish once the changes are in place.</param>
public sealed record ViewUpdate(
    int Sequence, IReadOnlyList<ViewChange> Changes, IReadOnlyList<MapPosition> Explored, IReadOnlyList<MapPosition>? Sight,
    IReadOnlyList<JsonNode> Events) : NetMessage;

/// <summary>
/// One piece of a client's view: <paramref name="Kind"/> (<c>game</c>, <c>player</c>, <c>hero</c>, <c>object</c>, <c>memory</c>, <c>retired</c>,
/// <c>caravans</c>) and the id of that hero, object or player (0 for the others), as <see cref="StateCodec"/> writes it; null takes it away.
/// </summary>
public sealed record ViewChange(string Kind, int Id, JsonNode? Value);

/// <summary>The host turns the client away; the connection closes after it.</summary>
/// <param name="Reason">Why, in the host's words, which a client of any version can show.</param>
public sealed record JoinRefused(string Reason) : NetMessage
{
    /// <summary>The same reason as a line, for a client whose tables have it to read in its own language.</summary>
    public KeyedLine? Line { get; init; }

    /// <summary>The refusal that says <paramref name="reason"/> both ways.</summary>
    internal static JoinRefused For(KeyedLine reason) => new(reason.Text) { Line = reason };
}

/// <summary>How a colour of a LAN game is played, as the host sets it in the lobby (ADR-194).</summary>
public enum SeatKind
{
    /// <summary>On the host's computer.</summary>
    Host,

    /// <summary>By a player on another computer: one who has joined it (<see cref="LobbySeat.Player"/>) or, while nobody has, an open colour.</summary>
    Remote,

    /// <summary>By the computer, on the host.</summary>
    Computer,
}

/// <summary>
/// A colour of the game in the lobby (ADR-194): how it is played, the name of whoever plays it (the host's player, the client that took it; null
/// for an open colour or the computer) and what the host chose for it (town, hero, team), which each computer reads in its own language.
/// </summary>
/// <param name="Id">The colour.</param>
/// <param name="Colour">Its name ("Red").</param>
/// <param name="Kind">How it is played.</param>
/// <param name="Player">Who plays it; null while open, and for the computer.</param>
/// <param name="Details">The town, hero and team chosen for it.</param>
public sealed record LobbySeat(PlayerId Id, string Colour, SeatKind Kind, string? Player, KeyedLine Details)
{
    /// <summary>Whether the joined player of this remote colour is ready for the current lobby revision.</summary>
    public bool Ready { get; init; }
}

/// <summary>
/// The game a LAN host is setting up (ADR-194), as every computer in its lobby sees it: the map, its settings as lines (the clients need no copy
/// of the map or the template), its colours and the players who have joined without a colour yet.
/// </summary>
/// <param name="Host">The host's player.</param>
/// <param name="Game">The map, or "Random map: " and the template.</param>
/// <param name="Settings">One line per setting (size, fog, complexity, timer, ...).</param>
/// <param name="Seats">The colours of the game, in order.</param>
/// <param name="Waiting">The joined players who have no colour.</param>
public sealed record LobbyState(string Host, KeyedLine Game, IReadOnlyList<KeyedLine> Settings, IReadOnlyList<LobbySeat> Seats, IReadOnlyList<string> Waiting)
{
    /// <summary>The open colours: played on another computer, nobody has taken them yet.</summary>
    public IEnumerable<LobbySeat> Open => Seats.Where(LanListing.CanTake);
}

/// <summary>The lobby as it stands now, the client's colour in it (null while it has none) and the revision readiness applies to.</summary>
/// <param name="Lobby">The host's current lobby snapshot.</param>
/// <param name="Seat">The client's colour, or null while it waits for one.</param>
/// <param name="Revision">Increases when the setup or a seat assignment changes.</param>
public sealed record LobbyUpdate(LobbyState Lobby, PlayerId? Seat, long Revision = 0) : NetMessage;

/// <summary>A client in the lobby asks for an open colour (in place of the one it has).</summary>
public sealed record TakeSeat(PlayerId Seat) : NetMessage;

/// <summary>A seated client marks itself ready for the lobby setup revision it has seen; a stale revision is ignored.</summary>
public sealed record LobbyReady(long Revision, bool Ready) : NetMessage;

/// <summary>A player writes in the chat; the host passes it to everyone (<see cref="ChatLine"/>).</summary>
public sealed record ChatSay(string Text) : NetMessage;

/// <summary>A line of the chat a player wrote, by name.</summary>
public sealed record ChatLine(string From, string Text) : NetMessage;

/// <summary>A line the host's game itself writes in the chat (who joined, who left), which each computer reads in its own language.</summary>
public sealed record ChatNotice(KeyedLine Line) : NetMessage;

/// <summary>A client's command for its own colour; <paramref name="Sequence"/> numbers it, so a refusal can name it.</summary>
public sealed record SendCommand(int Sequence, GameCommand Command) : NetMessage;

/// <summary>The host refused the client's command number <paramref name="Sequence"/> for <paramref name="Reason"/>; nothing changed.</summary>
public sealed record CommandRefused(int Sequence, KeyedLine Reason) : NetMessage;

/// <summary>
/// The game is paused for everyone while a colour played on another computer has nobody to play it (ADR-195): why; null when the game goes on
/// again.
/// </summary>
public sealed record GamePaused(KeyedLine? Reason) : NetMessage
{
    /// <summary>The colour or colours holding up the game and why each waits for a player.</summary>
    public IReadOnlyList<PausedPlayer> Waiting { get; init; } = [];
}

/// <summary>A remote colour holding up the game, and why it waits for a player.</summary>
/// <param name="Seat">The colour.</param>
/// <param name="Player">The in-game player name of that colour.</param>
/// <param name="Reason">Why the colour waits for a player.</param>
public sealed record PausedPlayer(PlayerId Seat, string Player, KeyedLine Reason);

/// <summary>
/// A client asks for the game's whole record (ADR-196), to save it on its computer: labelled <paramref name="SaveName"/> for a save, without a
/// label (null) for a replay. <paramref name="Request"/> numbers it, so the answer (<see cref="RecordSent"/>) can name it.
/// </summary>
public sealed record RecordRequest(int Request, string? SaveName) : NetMessage;

/// <summary>The host's answer to <see cref="RecordRequest"/> number <paramref name="Request"/>: the record, or why there is none.</summary>
public sealed record RecordSent(int Request, GameRecordDocument? Record, KeyedLine? Error) : NetMessage;

/// <summary>The host's turn timer as it shows now (ADR-198): the one clock of a LAN game, which the clients show; sent when it changes.</summary>
public sealed record ClockUpdate(TurnClock Clock) : NetMessage;

/// <summary>Turns messages into JSON and back, with the save files' settings for the commands and records they carry.</summary>
public static class NetSerializer
{
    /// <summary>Raised whenever a message changes shape; a host and a client of different versions do not play together.</summary>
    public const int ProtocolVersion = 17;

    /// <summary>
    /// A hash of every field the views carry (<see cref="StateCodec.SchemaHash"/>, ADR-218): two builds whose game pieces differ have different
    /// ones, even under one <see cref="ProtocolVersion"/>, and do not play together.
    /// </summary>
    public static string Schema => StateCodec.SchemaHash;

    /// <summary>
    /// Why a host that plays with <paramref name="content"/> turns <paramref name="request"/> away for its version: another protocol, another
    /// schema or other content tables; null when they match.
    /// </summary>
    internal static KeyedLine? VersionRefusal(JoinRequest request, ContentCatalogs content) =>
        request.Protocol != ProtocolVersion
            ? KeyedLine.Of("lan.refused.protocol", ("host", ProtocolVersion), ("client", request.Protocol))
            : request.Schema != Schema
                ? KeyedLine.Of("lan.refused.schema", ("host", Schema), ("client", request.Schema ?? "?"))
                : request.Content != ContentDigest.Of(content)
                    ? KeyedLine.Of("lan.refused.content", ("host", ContentDigest.Of(content)), ("client", request.Content ?? "?"))
                    : null;

    /// <summary>What a client sends its host, by the name in <c>"type"</c>; the host reads nothing else.</summary>
    private static readonly IReadOnlyList<(Type Type, string Name)> ClientToHost =
    [
        (typeof(JoinRequest), "join"),
        (typeof(SendCommand), "command"),
        (typeof(TakeSeat), "takeSeat"),
        (typeof(LobbyReady), "lobbyReady"),
        (typeof(ChatSay), "say"),
        (typeof(RoutePlanUpdate), "routePlan"),
        (typeof(RecordRequest), "askRecord"),
    ];

    /// <summary>What a host sends its clients, by the name in <c>"type"</c>; a client reads nothing else.</summary>
    private static readonly IReadOnlyList<(Type Type, string Name)> HostToClient =
    [
        (typeof(JoinAccepted), "joined"),
        (typeof(JoinRefused), "refusedJoin"),
        (typeof(ViewUpdate), "view"),
        (typeof(CommandRefused), "refused"),
        (typeof(LobbyUpdate), "lobby"),
        (typeof(ChatLine), "chat"),
        (typeof(ChatNotice), "notice"),
        (typeof(GamePaused), "paused"),
        (typeof(RecordSent), "record"),
        (typeof(ClockUpdate), "clock"),
    ];

    private static readonly HashSet<string> ClientToHostNames = [.. ClientToHost.Select(m => m.Name)];
    private static readonly HashSet<string> HostToClientNames = [.. HostToClient.Select(m => m.Name)];

    private static readonly JsonSerializerOptions WriteOptions = CreateOptions(strict: false, [.. ClientToHost, .. HostToClient]);
    private static readonly JsonSerializerOptions FromHostOptions = CreateOptions(strict: false, HostToClient);
    private static readonly JsonSerializerOptions FromClientOptions = CreateOptions(strict: true, ClientToHost);

    public static byte[] Serialize(NetMessage message) => JsonSerializer.SerializeToUtf8Bytes(message, WriteOptions);

    internal static void Write(Utf8JsonWriter writer, NetMessage message) => JsonSerializer.Serialize(writer, message, WriteOptions);

    /// <summary>
    /// Reads one message; throws <see cref="JsonException"/> for anything else. Each side reads only the other side's messages: the host a
    /// client's (<paramref name="fromClient"/>), a client its host's; a message of the wrong way is refused by the name it starts with, before its
    /// body is read (<see cref="Serialize"/> writes the name first). What the host reads from a client must also hold what its type says (B4): no
    /// null where none is allowed, no field left out that has no default and may not be null (a null is written as no field), so the link closes
    /// before the host acts on it. What a client reads from its host is not held to that: the host runs the game, and its client must still
    /// join whatever game the host has (map and save files themselves are read strictly, ADR-526).
    /// </summary>
    public static NetMessage Deserialize(ReadOnlySpan<byte> json, bool fromClient)
    {
        if (LeadingType(json) is { } name && !(fromClient ? ClientToHostNames : HostToClientNames).Contains(name))
        {
            // The name is told only when it is one of the game's own: the other side's bytes never go into a reason the chat may announce.
            throw new JsonException(
                !(fromClient ? HostToClientNames : ClientToHostNames).Contains(name) ? "A message of no kind this game knows."
                : fromClient ? $"A host's message ({name}) came from a client."
                : $"A client's message ({name}) came from the host.");
        }

        try
        {
            return JsonSerializer.Deserialize<NetMessage>(json, fromClient ? FromClientOptions : FromHostOptions)
                   ?? throw new JsonException("An empty message.");
        }
        catch (JsonException e)
        {
            // The serializer's text quotes the message (a kind or a field's name it did not know): only where it failed goes on.
            throw new JsonException($"A message that could not be read (line {e.LineNumber}, byte {e.BytePositionInLine}).", e);
        }
    }

    /// <summary>The message's <c>"type"</c> when it is its first field, as <see cref="Serialize"/> writes it; null otherwise.</summary>
    private static string? LeadingType(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json);
        return reader.Read() && reader.TokenType == JsonTokenType.StartObject
               && reader.Read() && reader.TokenType == JsonTokenType.PropertyName && reader.ValueTextEquals("type"u8)
               && reader.Read() && reader.TokenType == JsonTokenType.String
            ? reader.GetString()
            : null;
    }

    private static JsonSerializerOptions CreateOptions(bool strict, IReadOnlyList<(Type Type, string Name)> messages)
    {
        var options = GameRecordSerializer.CreateOptions(info => Modify(info, messages));
        options.WriteIndented = false;
        options.RespectNullableAnnotations = strict;
        options.RespectRequiredConstructorParameters = strict;
        return options;
    }

    private static void Modify(JsonTypeInfo info, IReadOnlyList<(Type Type, string Name)> messages)
    {
        AddMessageTypes(info, messages);
        OptionalWhenNullable(info);
        LeaveOutWrittenText(info);
    }

    /// <summary>A line goes as its key and arguments: what it says in the sender's language (<see cref="KeyedLine.Text"/>) stays behind.</summary>
    private static void LeaveOutWrittenText(JsonTypeInfo info)
    {
        if (info.Type == typeof(KeyedLine)
            && info.Properties.FirstOrDefault(p => string.Equals(p.Name, nameof(KeyedLine.Text), StringComparison.OrdinalIgnoreCase)) is { } written)
        {
            info.Properties.Remove(written);
        }
    }

    /// <summary>A field that may be null is not written when it is, so it may be left out, default or not.</summary>
    private static void OptionalWhenNullable(JsonTypeInfo info)
    {
        foreach (var property in info.Properties)
        {
            if (property.IsRequired && property.IsSetNullable)
            {
                property.IsRequired = false;
            }
        }
    }

    private static void AddMessageTypes(JsonTypeInfo info, IReadOnlyList<(Type Type, string Name)> messages)
    {
        if (info.Type != typeof(NetMessage))
        {
            return;
        }

        info.PolymorphismOptions = new JsonPolymorphismOptions
        {
            TypeDiscriminatorPropertyName = "type",
            UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
        };
        foreach (var (type, name) in messages)
        {
            info.PolymorphismOptions.DerivedTypes.Add(new JsonDerivedType(type, name));
        }
    }
}
