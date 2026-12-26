using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Network;

/// <summary>
/// What a link to a LAN host may cost it (ADR-203): anyone on the network can connect, so a link that has not joined, or one that floods, must
/// not take the host's memory or its frames.
/// </summary>
public static class NetLimits
{
    /// <summary>
    /// The biggest message a host reads from a client (<see cref="TcpGameListener"/>): a client sends joins, colours, chat (cut to
    /// <see cref="ChatText.MaxLength"/>), commands and record requests, all far smaller. The client's end reads up to
    /// <see cref="TcpConnection.MaxMessageBytes"/>: the host sends the map and whole records.
    /// </summary>
    public const int MaxClientMessageBytes = 64 * 1024;

    /// <summary>The messages a client's link may have waiting for the host's next <c>Poll</c>; one more and the link is closed.</summary>
    public const int MaxClientMessagesWaiting = 256;

    /// <summary>
    /// The messages a client's link to its host may have waiting for the client's next <c>Poll</c>, which takes them all; one more and the link is
    /// closed. A host sends a few a frame (its views, the chat, refusals); a host on the network that floods must not take the client's memory.
    /// </summary>
    public const int MaxHostMessagesWaiting = 65_536;

    /// <summary>
    /// The bytes of the messages that may wait so (<see cref="MaxHostMessagesWaiting"/>): two of the biggest a host sends
    /// (<see cref="TcpConnection.MaxMessageBytes"/>), where a whole game's record on a big map is a few megabytes.
    /// </summary>
    public const long MaxHostBytesWaiting = 2L * TcpConnection.MaxMessageBytes;

    /// <summary>The messages a host takes from one link in one <c>Poll</c>; the rest wait for the next.</summary>
    public const int MaxMessagesPerPoll = 16;

    /// <summary>The links that have not joined yet a host keeps at once; one more is turned away.</summary>
    public const int MaxUnjoined = 8;

    /// <summary>
    /// The links a <see cref="TcpGameListener"/> keeps for the host's next <c>Poll</c> (each with two threads); one more is turned away at once,
    /// threadless. A host takes them every frame, and more than <see cref="MaxUnjoined"/> at once would be turned away there anyway.
    /// </summary>
    public const int MaxPendingLinks = MaxUnjoined;

    /// <summary>
    /// The hosts' answers a <see cref="LanBrowser"/> keeps for its next <c>Poll</c>; more are dropped until it takes them. Each host answers a probe
    /// once or twice (a host on the browser's computer hears the broadcast and the loopback probe): far more than a LAN holds.
    /// </summary>
    public const int MaxAnswersWaiting = 64;

    /// <summary>The games a <see cref="LanBrowser"/> lists at once; an answer from another address is dropped while it lists that many.</summary>
    public const int MaxGamesFound = 64;

    /// <summary>The longest host's name and game a <see cref="LanBrowser"/> keeps of an answer (a name is at most <see cref="ChatText.MaxLength"/>).</summary>
    public const int MaxDiscoveryText = ChatText.MaxLength;

    /// <summary>Why a link is turned away when too many are joining at once.</summary>
    internal static KeyedLine TooManyJoining { get; } = KeyedLine.Of("lan.refused.too-many");

    /// <summary>How long a new link has to send its <see cref="JoinRequest"/>.</summary>
    public static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a colour waits between two <see cref="RecordRequest"/>s: each makes the host write the game's whole record. It is the colour's, so
    /// joining it again on a new link does not start it over.
    /// </summary>
    public static readonly TimeSpan RecordInterval = TimeSpan.FromSeconds(5);

    /// <summary>The players in a lobby without a colour (none is open) at once; one more joining is turned away.</summary>
    public const int MaxWaitingForColour = 8;

    /// <summary>
    /// The commands of one client the host takes in <see cref="CommandWindow"/> (ADR-525); one more is refused, and changes nothing. Every command
    /// taken is in the game's log for good, so a client that sends them as fast as it may (<see cref="MaxMessagesPerPoll"/> a frame, a setting
    /// changed back and forth even out of its turn) would grow the host's memory and every save without end. A person gives a command with a
    /// click, a few a second at the fastest; 100 in 20 seconds leaves a burst of 100 and five a second throughout, while a flooding client adds
    /// at most 18,000 an hour where it would add 50,000 a minute. Only a hero's walk sends many commands for one click, one a tile (ADR-761): a
    /// step that spends the hero's movement does not count, as the day's movement limits those.
    /// </summary>
    public const int Commands = 100;

    /// <summary>The span <see cref="Commands"/> counts over.</summary>
    public static readonly TimeSpan CommandWindow = TimeSpan.FromSeconds(20);

    /// <summary>Why a client's command beyond <see cref="Commands"/> is refused.</summary>
    internal static KeyedLine TooManyCommands { get; } = KeyedLine.Of("refusal.lan.too-many-commands");

    /// <summary>The chat lines a player may write in <see cref="ChatWindow"/>; the lines beyond are dropped, the writer told once.</summary>
    public const int ChatLines = 5;

    /// <summary>The span <see cref="ChatLines"/> counts over.</summary>
    public static readonly TimeSpan ChatWindow = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a link may go without sending anything of what waits for it (<see cref="TcpConnection"/>): the other side stopped reading, and the
    /// link is closed.
    /// </summary>
    public static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The bytes that may wait to be sent on a link (two of the biggest messages); one more closes it.</summary>
    public const long MaxBytesWaitingToSend = 2L * TcpConnection.MaxMessageBytes;

    /// <summary>How long a piece of what waits may take to go out once the link is closed (a refusal's reason); one slower drops the socket.</summary>
    public static readonly TimeSpan CloseLinger = TimeSpan.FromSeconds(2);

    /// <summary>Takes a new link unless <paramref name="unjoined"/> links already wait to join; turns it away (told why) otherwise.</summary>
    internal static bool AdmitNew(INetConnection connection, int unjoined)
    {
        if (unjoined < MaxUnjoined)
        {
            return true;
        }

        Refuse(connection, TooManyJoining);
        return false;
    }

    /// <summary>Turns away a link that has not joined within <see cref="JoinTimeout"/> of <paramref name="arrived"/>.</summary>
    internal static void CloseIfLate(INetConnection connection, DateTimeOffset arrived, DateTimeOffset now)
    {
        if (now - arrived > JoinTimeout)
        {
            Refuse(connection, KeyedLine.Of("lan.refused.late", ("seconds", (int)JoinTimeout.TotalSeconds)));
        }
    }

    /// <summary>Turns a link away: tells it why and closes it.</summary>
    internal static void Refuse(INetConnection connection, KeyedLine reason)
    {
        connection.Send(JoinRefused.For(reason));
        connection.Close(reason);
    }
}

/// <summary>How many commands of one client the host takes (<see cref="NetLimits.Commands"/> in <see cref="NetLimits.CommandWindow"/>, ADR-525).</summary>
internal sealed class CommandAllowance
{
    private readonly Queue<DateTimeOffset> _taken = new();

    /// <summary>Whether a command given at <paramref name="now"/> may run.</summary>
    public bool HasRoom(DateTimeOffset now)
    {
        while (_taken.Count > 0 && now - _taken.Peek() >= NetLimits.CommandWindow)
        {
            _taken.Dequeue();
        }

        return _taken.Count < NetLimits.Commands;
    }

    /// <summary>A command given at <paramref name="now"/> was taken (a refused one costs nothing: it is not logged).</summary>
    public void Took(DateTimeOffset now) => _taken.Enqueue(now);
}

/// <summary>
/// How much one link may write in the chat (<see cref="NetLimits.ChatLines"/> in <see cref="NetLimits.ChatWindow"/>), in the lobby and in the
/// game; a line beyond it is dropped and its writer told, once until a line goes through again.
/// </summary>
internal sealed class ChatAllowance
{
    private readonly Queue<DateTimeOffset> _written = new();
    private bool _told;

    /// <summary>Whether a line written at <paramref name="now"/> goes to the chat; when not, <paramref name="writer"/> is told (once).</summary>
    public bool Take(DateTimeOffset now, INetConnection writer)
    {
        while (_written.Count > 0 && now - _written.Peek() >= NetLimits.ChatWindow)
        {
            _written.Dequeue();
        }

        if (_written.Count < NetLimits.ChatLines)
        {
            _written.Enqueue(now);
            _told = false;
            return true;
        }

        if (!_told)
        {
            writer.Send(new ChatNotice(KeyedLine.Of("lan.chat.too-fast")));
            _told = true;
        }

        return false;
    }
}
