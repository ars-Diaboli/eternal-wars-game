using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Network;

/// <summary>
/// One end of a link between a host and a client (ADR-192). Messages arrive on a background thread and wait in a queue until the game's thread
/// takes them (<see cref="TryReceive"/>), so the game itself never runs on two threads.
/// </summary>
public interface INetConnection : IDisposable
{
    /// <summary>The other end, for messages ("192.168.1.20:47820").</summary>
    string Remote { get; }

    /// <summary>Whether the link is down. Messages that arrived before stay in the queue.</summary>
    bool IsClosed { get; }

    /// <summary>Why the link went down; null while it is up.</summary>
    KeyedLine? CloseReason { get; }

    /// <summary>Sends a message without waiting for the other side; nothing happens once the link is down.</summary>
    void Send(NetMessage message);

    /// <summary>The next message that has arrived, if any.</summary>
    bool TryReceive(out NetMessage message);

    /// <summary>Takes the link down for both ends; what was sent before still goes out, for a moment.</summary>
    void Close(KeyedLine reason);
}

/// <summary>
/// A link over TCP: each message is its length (4 bytes, big-endian) and its UTF-8 JSON (<see cref="NetSerializer"/>).
/// </summary>
/// <remarks>
/// <see cref="Send"/> never waits for the other side (ADR-203, ADR-230): the message waits in a queue that the link's own thread writes, so
/// neither the game's thread nor a busy thread pool holds it up; another thread of its own reads. A link whose other side stops reading is closed once a piece of the queue has
/// not gone out within <see cref="NetLimits.SendTimeout"/>, or at once when the queue holds more than
/// <see cref="NetLimits.MaxBytesWaitingToSend"/>. A closed link still writes what waits (a refusal's reason), each message not yet begun within
/// <see cref="NetLimits.CloseLinger"/>, then drops the socket.
/// </remarks>
public sealed class TcpConnection : INetConnection
{
    /// <summary>The biggest message read; a whole game's record on a big map is a few megabytes.</summary>
    public const int MaxMessageBytes = 64 * 1024 * 1024;

    private static readonly ArraySegment<byte> Heartbeat = new byte[4]; // protocol 8: empty frame, never enters the game queue
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    /// <summary>How much of a message one write hands the socket: the send timeout is each piece's.</summary>
    private const int WritePiece = 64 * 1024;

    private readonly ConcurrentQueue<(NetMessage Message, int Bytes)> _received = new();
    private readonly BlockingCollection<ArraySegment<byte>> _outgoing = [];
    private readonly int _maxMessageBytes;
    private readonly int _maxWaiting;
    private readonly long _maxBytesWaiting;
    private long _bytesWaiting;
    private readonly TimeProvider _clock;
    private readonly Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask> _write;
    private readonly TimeSpan _sendTimeout;
    private readonly long _maxBytesWaitingToSend;
    private readonly bool _fromClient;
    private long _bytesWaitingToSend;
    private KeyedLine? _closeReason;

    /// <param name="client">The connected socket.</param>
    /// <param name="maxMessageBytes">The biggest message read; a longer one closes the link before anything is allocated for it.</param>
    /// <param name="maxWaiting">The messages that may wait for <see cref="TryReceive"/>; one more closes the link.</param>
    /// <param name="sendTimeout">How long nothing may go out of what waits to be sent (<see cref="NetLimits.SendTimeout"/> unless set).</param>
    /// <param name="maxBytesWaitingToSend">The bytes that may wait to be sent; one more closes the link.</param>
    /// <param name="fromClient">The host's end of a client's link: what it reads is checked strictly (<see cref="NetSerializer.Deserialize"/>).</param>
    /// <param name="maxBytesWaiting">The bytes of the messages that may wait for <see cref="TryReceive"/>; one more closes the link.</param>
    public TcpConnection(
        TcpClient client, int maxMessageBytes = MaxMessageBytes, int maxWaiting = int.MaxValue, TimeSpan? sendTimeout = null,
        long maxBytesWaitingToSend = NetLimits.MaxBytesWaitingToSend, bool fromClient = false, long maxBytesWaiting = long.MaxValue)
        : this(client, TimeProvider.System, null, maxMessageBytes, maxWaiting, sendTimeout, maxBytesWaitingToSend, fromClient, maxBytesWaiting)
    {
    }

    internal TcpConnection(TcpClient client, TimeProvider clock, Func<ReadOnlyMemory<byte>, CancellationToken, ValueTask>? write = null,
        int maxMessageBytes = MaxMessageBytes, int maxWaiting = int.MaxValue, TimeSpan? sendTimeout = null,
        long maxBytesWaitingToSend = NetLimits.MaxBytesWaitingToSend, bool fromClient = false, long maxBytesWaiting = long.MaxValue)
    {
        _fromClient = fromClient;
        _maxMessageBytes = Math.Clamp(maxMessageBytes, 1, MaxMessageBytes);
        _maxWaiting = maxWaiting;
        _maxBytesWaiting = maxBytesWaiting;
        _sendTimeout = sendTimeout ?? NetLimits.SendTimeout;
        _maxBytesWaitingToSend = maxBytesWaitingToSend;
        _client = client;
        _client.NoDelay = true;
        _client.ReceiveTimeout = 20_000;
        _stream = client.GetStream();
        _clock = clock;
        _write = write ?? _stream.WriteAsync;
        Remote = client.Client.RemoteEndPoint?.ToString() ?? "?";
        new Thread(Read) { IsBackground = true, Name = $"LAN receive from {Remote}" }.Start();
        new Thread(Write) { IsBackground = true, Name = $"LAN send to {Remote}" }.Start();
    }

    public string Remote { get; }

    public bool IsClosed => Volatile.Read(ref _closeReason) is not null;

    public KeyedLine? CloseReason => Volatile.Read(ref _closeReason);

    /// <summary>
    /// Connects to a host, waiting for it (<see cref="ConnectAsync(string, int, TimeSpan, CancellationToken)"/>); throws <see cref="SocketException"/> or <see cref="TimeoutException"/>
    /// when no host answers.
    /// </summary>
#pragma warning disable CA2000 // The completed task returns its connection to the caller.
    public static TcpConnection Connect(string host, int port, TimeSpan timeout) => ConnectAsync(host, port, timeout).GetAwaiter().GetResult();
#pragma warning restore CA2000

    /// <summary>
    /// Connects to a host without holding up the caller's thread (the game's frames go on, P27). The task fails with <see cref="SocketException"/>,
    /// <see cref="TimeoutException"/> when no host answers within <paramref name="timeout"/>, <see cref="ArgumentException"/> for a bad address, or
    /// is cancelled by <paramref name="cancel"/>; the socket of a connection that fails or is cancelled is closed, and nothing is left running.
    /// </summary>
    public static Task<TcpConnection> ConnectAsync(string host, int port, TimeSpan timeout, CancellationToken cancel = default) =>
        ConnectAsync((client, token) => client.ConnectAsync(host, port, token), host, port, timeout, cancel);

    /// <summary><see cref="ConnectAsync(string, int, TimeSpan, CancellationToken)"/> with how the socket connects given (tests stand in a host that never answers).</summary>
    internal static async Task<TcpConnection> ConnectAsync(
        Func<TcpClient, CancellationToken, ValueTask> connect, string host, int port, TimeSpan timeout, CancellationToken cancel)
    {
        var client = new TcpClient();
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(timeout);
            try
            {
                await connect(client, limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
            {
                throw new TimeoutException(Texts.Line("lan.no-host", ("host", host), ("port", port), ("seconds", (int)Math.Round(timeout.TotalSeconds))));
            }
        }
        catch
        {
            client.Dispose();
            throw;
        }

        return new TcpConnection(client, maxWaiting: NetLimits.MaxHostMessagesWaiting, maxBytesWaiting: NetLimits.MaxHostBytesWaiting);
    }

    public void Send(NetMessage message)
    {
        if (IsClosed)
        {
            return;
        }

        var frame = SendFrame.Encode(message);
        if (Interlocked.Add(ref _bytesWaitingToSend, frame.Count) > _maxBytesWaitingToSend)
        {
            Release(frame);
            Drop(KeyedLine.Of("lan.closed.waiting", ("bytes", _maxBytesWaitingToSend)));
            return;
        }

        try
        {
            _outgoing.Add(frame);
        }
        catch (InvalidOperationException)
        {
            Release(frame); // Closed meanwhile.
        }
    }

    public bool TryReceive(out NetMessage message)
    {
        if (!_received.TryDequeue(out var received))
        {
            message = null!;
            return false;
        }

        Interlocked.Add(ref _bytesWaiting, -received.Bytes);
        message = received.Message;
        return true;
    }

    /// <summary>The message as it goes on the wire: its length, then its JSON.</summary>
    internal static byte[] Frame(NetMessage message)
    {
        var frame = SendFrame.Encode(message);
        try
        {
            return frame.ToArray();
        }
        finally
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(frame.Array!, clearArray: true);
        }
    }

    public void Close(KeyedLine reason)
    {
        if (!MarkClosed(reason))
        {
            return;
        }

        // What waits still goes out; the writer drops the socket once it has.
        _outgoing.CompleteAdding();
    }

    public void Dispose() => Close(KeyedLine.Of("lan.closed.connection"));

    /// <summary>Takes the link down at once, dropping what waits to be sent.</summary>
    private void Drop(KeyedLine reason)
    {
        MarkClosed(reason);
        _outgoing.CompleteAdding();
        _client.Dispose();
    }

    private bool MarkClosed(KeyedLine reason) => Interlocked.CompareExchange(ref _closeReason, reason, null) is null;

    private void Release(ArraySegment<byte> frame)
    {
        if (frame != Heartbeat)
        {
            Interlocked.Add(ref _bytesWaitingToSend, -frame.Count);
            System.Buffers.ArrayPool<byte>.Shared.Return(frame.Array!, clearArray: true);
        }
    }

    private ArraySegment<byte>? NextFrame()
    {
        if (_outgoing.TryTake(out var ready))
        {
            return ready;
        }

        using var idle = new CancellationTokenSource(TimeSpan.FromSeconds(5), _clock);
        try
        {
            return _outgoing.TryTake(out var frame, Timeout.Infinite, idle.Token) ? frame : (ArraySegment<byte>?)null;
        }
        catch (OperationCanceledException) when (idle.IsCancellationRequested)
        {
            return IsClosed ? (ArraySegment<byte>?)null : Heartbeat;
        }
    }

    /// <summary>Only the writer waits. Start a fresh deadline for each piece, never while the queue is idle.</summary>
    private void Write()
    {
        var timeout = _sendTimeout;
        try
        {
            while (NextFrame() is { } frame)
            {
                timeout = IsClosed ? NetLimits.CloseLinger : _sendTimeout;
                try
                {
                    for (var at = 0; at < frame.Count; at += WritePiece)
                    {
                        using var limit = new CancellationTokenSource(timeout, _clock);
                        _write(frame.AsMemory(at, Math.Min(WritePiece, frame.Count - at)), limit.Token).AsTask().GetAwaiter().GetResult();
                    }
                }
                finally
                {
                    Release(frame);
                }
            }

            _client.Dispose();
        }
        catch (Exception e) when (e is OperationCanceledException or IOException { InnerException: SocketException { SocketErrorCode: SocketError.TimedOut } })
        {
            Drop(KeyedLine.Of("lan.closed.not-sent", ("seconds", timeout.TotalSeconds)));
        }
        catch (Exception e)
        {
            Drop(KeyedLine.Written(e.Message));
        }
        finally
        {
            while (_outgoing.TryTake(out var abandoned))
            {
                Release(abandoned);
            }
        }
    }

    /// <summary>The link's own thread: reads messages with blocking reads into the queue <see cref="TryReceive"/> takes from.</summary>
    private void Read()
    {
        var header = new byte[4];
        try
        {
            while (!IsClosed)
            {
                _stream.ReadExactly(header);
                var length = BinaryPrimitives.ReadInt32BigEndian(header);
                if (length == 0)
                {
                    continue;
                }

                if (length < 0 || length > _maxMessageBytes)
                {
                    throw new InvalidDataException($"A message of {length} bytes (at most {_maxMessageBytes}).");
                }

                var body = new byte[length];
                _stream.ReadExactly(body);
                var message = NetSerializer.Deserialize(body, _fromClient);
                var waiting = Interlocked.Add(ref _bytesWaiting, length);
                _received.Enqueue((message, length));
                if (_received.Count > _maxWaiting)
                {
                    throw new InvalidDataException($"More than {_maxWaiting} messages waiting.");
                }

                if (waiting > _maxBytesWaiting)
                {
                    throw new InvalidDataException($"More than {_maxBytesWaiting} bytes of messages waiting.");
                }
            }
        }
        catch (EndOfStreamException)
        {
            Close(KeyedLine.Of("lan.closed.other-side"));
        }
        catch (Exception e)
        {
            // Whatever a message did (a bad length, bad JSON, a record that refused its values), the link goes down: a reader that stopped
            // with the link still up would leave its seat taken by nobody.
            Close(KeyedLine.Written(e.Message));
        }
    }
}

/// <summary>
/// Takes clients' connections on a TCP port (<see cref="DefaultPort"/> unless told otherwise) in the background; the host takes them from
/// <see cref="TryAccept"/>. A client's link reads small messages only (<see cref="NetLimits"/>). At most <see cref="NetLimits.MaxPendingLinks"/>
/// links wait for the host to take them; one more is told why and closed at once, before any thread is started for it.
/// </summary>
public sealed class TcpGameListener : IDisposable
{
    public const int DefaultPort = 47_820;

    private readonly TcpListener _listener;
    private readonly ConcurrentQueue<INetConnection> _accepted = new();
    private readonly int _maxPending;
    private readonly Lock _lifetime = new();
    private volatile bool _stopped;
    private volatile string? _fault;
    public string? Fault => _fault;

    /// <param name="port">The port; 0 takes any free one (<see cref="Port"/> says which).</param>
    /// <param name="loopbackOnly">Only this computer may connect (tests).</param>
    /// <param name="maxPending">The links that may wait for <see cref="TryAccept"/> (<see cref="NetLimits.MaxPendingLinks"/> unless set).</param>
    public TcpGameListener(int port = DefaultPort, bool loopbackOnly = false, int maxPending = NetLimits.MaxPendingLinks)
    {
        _maxPending = maxPending;
        _listener = new TcpListener(loopbackOnly ? IPAddress.Loopback : IPAddress.Any, port);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _ = Task.Run(AcceptAsync);
    }

    public int Port { get; }

    public bool TryAccept(out INetConnection connection) => _accepted.TryDequeue(out connection!);

    public void Dispose()
    {
        lock (_lifetime)
        {
            _stopped = true;
            _listener.Stop();
        }

        // Links the host already took are its responsibility. The listener still owns the rest.
        while (_accepted.TryDequeue(out var pending))
        {
            pending.Dispose();
        }
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync();
                }
                catch (SocketException e) when (e.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionAborted)
                {
                    continue;
                }

                if (_accepted.Count >= _maxPending)
                {
                    TurnAway(client);
                    continue;
                }

                lock (_lifetime)
                {
                    if (_stopped)
                    {
                        client.Dispose();
                        return;
                    }

#pragma warning disable CA2000 // The accept queue owns the connection until dequeued or drained on disposal.
                    try
                    {
                        _accepted.Enqueue(new TcpConnection(client, NetLimits.MaxClientMessageBytes, NetLimits.MaxClientMessagesWaiting, fromClient: true));
                    }
                    catch (Exception e) when (e is SocketException or IOException or InvalidOperationException)
                    {
                        // The client can disappear between accept and GetStream. The listener is still usable.
                        client.Dispose();
                    }
#pragma warning restore CA2000
                }
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException)
        {
            if (!_stopped)
            {
                _fault = e.Message;
            }
        }
    }

    /// <summary>A link beyond the cap: the refusal goes into the fresh socket's buffer without waiting (dropped if it does not fit), then it closes.</summary>
    private static void TurnAway(TcpClient client)
    {
        try
        {
            client.Client.Blocking = false;
            client.Client.Send(TcpConnection.Frame(JoinRefused.For(NetLimits.TooManyJoining)));
        }
        catch (SocketException)
        {
            // Gone already, or no room: the closed link says enough.
        }
        finally
        {
            client.Dispose();
        }
    }
}

/// <summary>
/// Two ends joined in memory, for tests and a host's own seat: each message still goes through <see cref="NetSerializer"/>, as over TCP.
/// </summary>
public sealed class LoopbackConnection : INetConnection
{
    private readonly ConcurrentQueue<NetMessage> _received = new();
    private LoopbackConnection _other = null!;
    private volatile KeyedLine? _closeReason;
    private readonly bool _fromClient;

    private LoopbackConnection(string remote, bool fromClient)
    {
        Remote = remote;
        _fromClient = fromClient;
    }

    public string Remote { get; }

    public bool IsClosed => _closeReason is not null;

    public KeyedLine? CloseReason => _closeReason;

    /// <summary>A host's end and a client's end.</summary>
    public static (LoopbackConnection Host, LoopbackConnection Client) Pair()
    {
        var host = new LoopbackConnection("client", fromClient: true);
        var client = new LoopbackConnection("host", fromClient: false);
        host._other = client;
        client._other = host;
        return (host, client);
    }

    public void Send(NetMessage message)
    {
        if (!IsClosed)
        {
            _other._received.Enqueue(NetSerializer.Deserialize(NetSerializer.Serialize(message), _other._fromClient));
        }
    }

    public bool TryReceive(out NetMessage message) => _received.TryDequeue(out message!);

    public void Close(KeyedLine reason)
    {
        _closeReason ??= reason;
        _other._closeReason ??= reason;
    }

    public void Dispose() => Close(KeyedLine.Of("lan.closed.connection"));
}
