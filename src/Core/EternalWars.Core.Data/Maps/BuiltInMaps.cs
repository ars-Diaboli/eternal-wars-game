using System.Text;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Data.Maps;

/// <summary>A map file that ships with the game: its file's name without the extension (<c>harvest-vale</c>) and what is known of it unloaded.</summary>
public sealed record BuiltInMap(string Key, MapFileSummary Summary)
{
    public string Name => Summary.Name;

    public string Description => Summary.Description;

    /// <summary>The map as its file has it, read anew each time.</summary>
    public MapDocument Load() => MapSerializer.Deserialize(Encoding.UTF8.GetString(BuiltInMaps.Bytes(Key)));

    /// <summary>The map as a game or the editor starts it.</summary>
    public GameState Create(ContentCatalogs? content = null, GameOptions? options = null) =>
        MapConverter.ToGameState(Load(), content, options ?? GameOptions.Default);
}

/// <summary>
/// The map files that ship with the game (ADR-759, embedded files in <c>src/Core/data/maps</c>): the game lists them with the maps written in code,
/// the editor among its sample maps. Only their fields are read for the list; a map's file is read again when it is played or opened.
/// </summary>
public static class BuiltInMaps
{
    private const string Prefix = "EternalWars.Maps.";

    /// <summary>Every shipped map file, by file name order.</summary>
    public static IReadOnlyList<BuiltInMap> All { get; } = typeof(BuiltInMaps).Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal) && n.EndsWith(MapSerializer.FileExtension, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal)
        .Select(n => n[Prefix.Length..^MapSerializer.FileExtension.Length])
        .Select(key => new BuiltInMap(key, MapFileSummary.Of(Bytes(key))))
        .ToList();

    /// <summary>The shipped map file with this name or file key, ignoring case.</summary>
    public static BuiltInMap? Find(string name) =>
        All.FirstOrDefault(m => string.Equals(m.Key, name, StringComparison.OrdinalIgnoreCase) || string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));

    internal static byte[] Bytes(string key)
    {
        using var stream = typeof(BuiltInMaps).Assembly.GetManifestResourceStream(Prefix + key + MapSerializer.FileExtension)!;
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
