using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Data.Stamps;

/// <summary>A shipped landscape (ADR-631). Its file key also names its preview. Only the document is shared between maps.</summary>
public sealed record LandscapeStamp(string Key, StampDocument Document)
{
    /// <summary>Terrain in order of coverage, so a narrow beach does not take top billing over the desert around it.</summary>
    public IReadOnlyList<TerrainType> Terrains { get; } = [.. Document.Terrain.SelectMany(row => row)
        .Where(c => c != ' ').GroupBy(c => c).OrderByDescending(group => group.Count()).Select(group => TerrainCodes.FromCode(group.Key))];

    /// <summary>The sites a hero can visit, using the destination map's names.</summary>
    public IEnumerable<string> Sites(MapObjectCatalog catalog) => Document.Objects.Where(o => o is not SceneryDocument)
        .Select(o => catalog.TryGet(o.Definition, out var entry) ? entry.Name : o.Definition).Distinct(StringComparer.Ordinal);
}

/// <summary>Read-only companions to personal stamps. No files are installed in the user's stamp folder.</summary>
public static class BuiltInStamps
{
    private const string Prefix = "EternalWars.Stamps.";

    public static IReadOnlyList<LandscapeStamp> All { get; } = [.. typeof(BuiltInStamps).Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal) && n.EndsWith(StampSerializer.FileExtension, StringComparison.Ordinal))
        .Select(Read).OrderBy(stamp => stamp.Document.Name, StringComparer.Ordinal)];

    private static LandscapeStamp Read(string resource)
    {
        using var stream = typeof(BuiltInStamps).Assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return new LandscapeStamp(resource[Prefix.Length..^StampSerializer.FileExtension.Length], StampSerializer.Deserialize(reader.ReadToEnd()));
    }
}
