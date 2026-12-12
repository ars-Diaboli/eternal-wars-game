using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Where <see cref="GameStateDigest"/> writes its canonical text (ADR-536): a pooled buffer of characters handed on when full, to
/// <see cref="DigestHash"/> (encoded as UTF-8 into an incremental SHA-256, the text never built whole) or to <see cref="DigestText"/> (the
/// text kept). Both take the same characters from the same writing code, so a digest is always the hash of <see cref="GameStateDigest.Describe"/>.
/// </summary>
internal abstract class DigestWriter : IDisposable
{
    /// <summary>The characters gathered before they are handed on.</summary>
    internal const int BufferSize = 16 * 1024;

    private char[] _buffer = ArrayPool<char>.Shared.Rent(BufferSize);
    private int _length;

    /// <summary>
    /// Writes one line and its line feed. The holes are formatted as <see cref="FormattableString.Invariant"/> formats them; a hole that is
    /// itself a string (an interpolation inside, a type's <c>ToString</c>) is written as it comes.
    /// </summary>
    public void Line([InterpolatedStringHandlerArgument("")] ref DigestLine line) => Append('\n');

    public void Append(char value)
    {
        if (_length == _buffer.Length)
        {
            Flush();
        }

        _buffer[_length++] = value;
    }

    public void Append(ReadOnlySpan<char> value)
    {
        while (value.Length > 0)
        {
            if (_length == _buffer.Length)
            {
                Flush();
            }

            var count = Math.Min(value.Length, _buffer.Length - _length);
            value[..count].CopyTo(_buffer.AsSpan(_length));
            _length += count;
            value = value[count..];
        }
    }

    /// <summary>
    /// Writes <paramref name="value"/> as <see cref="string.Format(IFormatProvider, string, object[])"/> writes an argument with
    /// <paramref name="provider"/> (null: the current culture, as a plain interpolation): formatted in place when it can be, else its
    /// <see cref="IFormattable.ToString(string, IFormatProvider)"/>, else its <c>ToString()</c>, nothing for null.
    /// </summary>
    public void Append<T>(T value, IFormatProvider? provider)
    {
        if (value is IFormattable)
        {
            if (value is ISpanFormattable)
            {
                if (TryFormat(value, provider))
                {
                    return;
                }

                Flush();
                if (TryFormat(value, provider))
                {
                    return;
                }
            }

            Append(((IFormattable)value).ToString(null, provider));
            return;
        }

        Append(value?.ToString());
    }

    /// <summary>An int as <see cref="Append{T}"/> writes it, without boxing it (most of the text's holes are ints).</summary>
    public void Append(int value, IFormatProvider? provider)
    {
        if (!value.TryFormat(_buffer.AsSpan(_length), out var written, default, provider))
        {
            Flush();
            value.TryFormat(_buffer, out written, default, provider);
        }

        _length += written;
    }

    /// <summary>A map position as <see cref="MapPosition.ToString"/> writes it, without the string.</summary>
    public void Append(MapPosition position)
    {
        Append('(');
        Append(position.X, null);
        Append(',');
        Append(position.Y, null);
        Append(",L");
        Append(position.Level, null);
        Append(')');
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Takes the next characters of the text, in order.</summary>
    protected abstract void Take(ReadOnlySpan<char> chars);

    /// <summary>Hands the gathered characters on.</summary>
    protected void Flush()
    {
        if (_length > 0)
        {
            Take(_buffer.AsSpan(0, _length));
            _length = 0;
        }
    }

    /// <summary>Gives the pooled buffer back.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing && _buffer.Length > 0)
        {
            ArrayPool<char>.Shared.Return(_buffer);
            _buffer = [];
        }
    }

    private bool TryFormat<T>(T value, IFormatProvider? provider)
    {
        if (!((ISpanFormattable)value!).TryFormat(_buffer.AsSpan(_length), out var written, default, provider))
        {
            return false;
        }

        _length += written;
        return true;
    }
}

/// <summary>A digest line's holes written straight into a <see cref="DigestWriter"/>, formatted in the invariant culture.</summary>
[InterpolatedStringHandler]
internal readonly ref struct DigestLine
{
    private readonly DigestWriter _writer;

    public DigestLine(int literalLength, int formattedCount, DigestWriter writer)
    {
        _ = literalLength;
        _ = formattedCount;
        _writer = writer;
    }

    public void AppendLiteral(string value) => _writer.Append(value);

    public void AppendFormatted(string? value) => _writer.Append(value);

    public void AppendFormatted(int value) => _writer.Append(value, CultureInfo.InvariantCulture);

    public void AppendFormatted(MapPosition value) => _writer.Append(value);

    public void AppendFormatted<T>(T value) => _writer.Append(value, CultureInfo.InvariantCulture);
}

/// <summary>The digest itself: the text encoded as UTF-8 (as <see cref="Encoding.UTF8"/> encodes a string) into an incremental SHA-256.</summary>
internal sealed class DigestHash : DigestWriter
{
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private readonly Encoder _encoder = Encoding.UTF8.GetEncoder();
    private byte[] _bytes = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetMaxByteCount(BufferSize));

    /// <summary>The hash's first 8 bytes in upper-case hex, the digest's form.</summary>
    public string Finish()
    {
        Flush();
        // A high surrogate left at the end is written as the whole string's encoding writes it.
        var count = _encoder.GetBytes([], _bytes, flush: true);
        _hash.AppendData(_bytes, 0, count);
        Span<byte> hash = stackalloc byte[32];
        _hash.GetHashAndReset(hash);
        return Convert.ToHexString(hash[..8]);
    }

    protected override void Take(ReadOnlySpan<char> chars)
    {
        // The encoder keeps a surrogate pair split between two buffers whole.
        var count = _encoder.GetBytes(chars, _bytes, flush: false);
        _hash.AppendData(_bytes, 0, count);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hash.Dispose();
            if (_bytes.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_bytes);
                _bytes = [];
            }
        }

        base.Dispose(disposing);
    }
}

/// <summary>The digest's text, kept (<see cref="GameStateDigest.Describe"/>).</summary>
internal sealed class DigestText : DigestWriter
{
    private readonly StringBuilder _text = new();

    public override string ToString()
    {
        Flush();
        return _text.ToString();
    }

    protected override void Take(ReadOnlySpan<char> chars) => _text.Append(chars);
}
