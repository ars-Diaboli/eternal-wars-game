using System.Text;
using EternalWars.Core.Data;

namespace EternalWars.Core.Tests.Data;

/// <summary>User files (maps, templates, stamps, campaigns, zone presets, settings, ranking) are written whole or not at all.</summary>
[Trait("Category", "Guard")]
public sealed class AtomicFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ew-atomic-" + Guid.NewGuid().ToString("N"));

    public AtomicFileTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void WriteAllText_WritesTheBytesOfFileWriteAllText_AndLeavesNoPartFile()
    {
        var path = Path.Combine(_folder, "a.json");
        var expected = Path.Combine(_folder, "expected.json");
        File.WriteAllText(path, "old");
        File.WriteAllText(expected, "{ \"name\": \"Éire\" }");

        AtomicFile.WriteAllText(path, "{ \"name\": \"Éire\" }");

        Assert.Equal(File.ReadAllBytes(expected), File.ReadAllBytes(path));
        Assert.Equal(new[] { expected, path }.Order(StringComparer.Ordinal), Directory.GetFiles(_folder).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AWriteThatFailsPartWay_LeavesTheFileAtItsPathAsItWas()
    {
        var path = Path.Combine(_folder, "kept.json");
        File.WriteAllText(path, "the user's map");

        Assert.Throws<IOException>(() => AtomicFile.Write(path, stream =>
        {
            stream.Write(Encoding.UTF8.GetBytes("half a ma"));
            throw new IOException("The disk is full.");
        }));

        Assert.Equal("the user's map", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(_folder));
    }

    /// <summary>Every way of opening a file to write it in place: the <c>File</c> helpers (async ones too), a stream writer on a path, a stream that creates or truncates.</summary>
    private static readonly System.Text.RegularExpressions.Regex InPlaceWrite = new(
        @"(?<!\w)File\.((WriteAll|AppendAll)\w*|Create|CreateText|OpenWrite)\(|new StreamWriter\(|FileMode\.(Create|CreateNew|Truncate|Append|OpenOrCreate)\b");

    /// <summary>The core writes a user's file only through <see cref="AtomicFile"/> (or a temp file moved into place, as saves do).</summary>
    [Fact]
    public void TheCore_WritesNoFileInPlace()
    {
        var core = Path.Combine(Root(), "src", "Core");
        var offenders = Directory.GetFiles(core, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && Path.GetFileName(f) != nameof(AtomicFile) + ".cs")
            .Where(f => File.ReadLines(f).Any(InPlaceWrite.IsMatch))
            .Select(f => Path.GetRelativePath(core, f).Replace('\\', '/'))
            .ToList();

        Assert.Empty(offenders);
    }

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}
