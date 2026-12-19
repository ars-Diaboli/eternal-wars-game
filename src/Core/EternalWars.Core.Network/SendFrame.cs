using System.Buffers;
using System.Buffers.Binary;
using System.Text.Json;

namespace EternalWars.Core.Network;

/// <summary>One pooled TCP frame. Ownership passes to the writer only after the enqueue succeeds.</summary>
internal sealed class SendFrame : IBufferWriter<byte>, IDisposable
{
    private byte[] _bytes = ArrayPool<byte>.Shared.Rent(1024);

    public int Length { get; private set; } = 4;

    public static ArraySegment<byte> Encode(NetMessage message)
    {
        using var frame = new SendFrame();
        using var writer = new Utf8JsonWriter(frame);
        NetSerializer.Write(writer, message);
        writer.Flush();
        BinaryPrimitives.WriteInt32BigEndian(frame._bytes, frame.Length - 4);
        var data = new ArraySegment<byte>(frame._bytes, 0, frame.Length);
        frame._bytes = [];
        return data;
    }

    public void Advance(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, _bytes.Length - Length);
        Length += count;
    }

    public Span<byte> GetSpan(int sizeHint = 0) => GetMemory(sizeHint).Span;

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sizeHint);
        if (_bytes.Length - Length < Math.Max(1, sizeHint))
        {
            var next = ArrayPool<byte>.Shared.Rent(Math.Max(checked(Length + sizeHint), checked(_bytes.Length * 2)));
            _bytes.AsSpan(0, Length).CopyTo(next);
            ArrayPool<byte>.Shared.Return(_bytes, clearArray: true);
            _bytes = next;
        }

        return _bytes.AsMemory(Length);
    }

    public void Dispose()
    {
        if (_bytes.Length != 0)
        {
            ArrayPool<byte>.Shared.Return(_bytes, clearArray: true);
            _bytes = [];
        }
    }
}
