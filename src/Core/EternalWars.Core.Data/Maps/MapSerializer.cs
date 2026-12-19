using System.Text.Json;

namespace EternalWars.Core.Data.Maps;

public static class MapSerializer
{
    public const string FileExtension = ".ewmap.json";

    public static string Serialize(MapDocument document) => JsonSerializer.Serialize(document, JsonDefaults.Options);

    /// <summary>
    /// Reads a map file of any version: an older one is upgraded to the current format first (<see cref="MapMigrations"/>, ADR-174). Throws
    /// <see cref="FormatException"/> for a file that is no map (ADR-526: held to the model's nullable annotations) and
    /// <see cref="NotSupportedException"/> for one from a newer game.
    /// </summary>
    public static MapDocument Deserialize(string json)
    {
        try
        {
            var utf8 = System.Text.Encoding.UTF8.GetBytes(json);
            return (MapMigrations.Upgrade(utf8) is { } upgraded
                       ? upgraded.Deserialize<MapDocument>(JsonDefaults.ReadOptions)
                       : JsonSerializer.Deserialize<MapDocument>(utf8, JsonDefaults.ReadOptions))
                   ?? throw new FormatException("Map file is empty.");
        }
        catch (JsonException e)
        {
            throw new FormatException($"Not a map file: {e.Message}", e);
        }
    }

    public static void Save(MapDocument document, string path) => AtomicFile.WriteAllText(path, Serialize(document));

    public static MapDocument Load(string path) => Deserialize(File.ReadAllText(path));
}
