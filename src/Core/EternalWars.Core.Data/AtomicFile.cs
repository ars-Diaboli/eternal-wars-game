using System.Text;

namespace EternalWars.Core.Data;

/// <summary>
/// Writes a user's file whole or not at all: the bytes go to a file beside the target, which is flushed and then moved over the target. A write
/// that fails part way (a crash, a full disk, a serializer that throws) leaves the file at the path as it was and no part file behind.
/// </summary>
public static class AtomicFile
{
    /// <summary>The suffix of the file written beside the target before the move.</summary>
    public const string PartSuffix = ".part";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Writes <paramref name="text"/> as UTF-8 without a byte order mark: the bytes <see cref="File.WriteAllText(string, string?)"/> writes.</summary>
    public static void WriteAllText(string path, string text) => Write(path, stream =>
    {
        var bytes = Utf8.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    });

    /// <summary>Writes what <paramref name="write"/> puts in the stream, replacing the file at <paramref name="path"/> only once it is complete.</summary>
    public static void Write(string path, Action<Stream> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        var part = path + PartSuffix;
        try
        {
            using (var stream = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }

            File.Move(part, path, overwrite: true);
        }
        catch
        {
            File.Delete(part);
            throw;
        }
    }
}
