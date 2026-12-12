using System.Globalization;
using System.Text.Json;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;

namespace EternalWars.Core.Data.Maps;

/// <summary>
/// What the new-game screen lists of a map file before it is chosen (ADR-201, ADR-204): the tab it is on (<see cref="MapKinds.Of(GameState)"/>) and its
/// size.
/// </summary>
public sealed record MapFileSummary(MapKind Kind, int Width, int Height)
{
    private static ReadOnlySpan<byte> Utf8Bom => [0xEF, 0xBB, 0xBF];

    /// <summary>
    /// The summary of a map file, read from its top-level fields without loading the map (P27): the size, the rules' switches, the players, the
    /// events and the towns' owners; the terrain is only passed over. A file of an older format is loaded and upgraded, as the game would. Throws
    /// <see cref="FormatException"/> for a file that is not a map (ADR-526), <see cref="NotSupportedException"/> for one from a newer game and
    /// <see cref="IOException"/> for one that cannot be read; a file whose fields read but whose map does not build is summed up all the same
    /// (choosing it says why).
    /// </summary>
    public static MapFileSummary Read(string path, ContentCatalogs? content = null) => Of(File.ReadAllBytes(path), content);

    /// <summary>The summary of a map file's bytes, as <see cref="Read"/> reads them.</summary>
    public static MapFileSummary Of(byte[] file, ContentCatalogs? content = null)
    {
        try
        {
            if (Peek(file) is { } summary)
            {
                return summary;
            }

            using var text = new StreamReader(new MemoryStream(file), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return Loaded(MapSerializer.Deserialize(text.ReadToEnd()), content);
        }
        catch (JsonException e)
        {
            throw new FormatException($"Not a map file: {e.Message}", e);
        }
    }

    /// <summary>The summary of a map as the game loads it, for a file <see cref="Peek"/> does not read.</summary>
    internal static MapFileSummary Loaded(MapDocument document, ContentCatalogs? content)
    {
        var state = MapConverter.ToGameState(document, content, GameOptions.Default);
        return new MapFileSummary(MapKinds.Of(state), state.Map.Width, state.Map.Height);
    }

    /// <summary>
    /// The summary read from a map file's text without building anything big: null when the file is of an older format (or names its version
    /// oddly), which is then loaded whole (<see cref="MapMigrations"/>).
    /// </summary>
    internal static MapFileSummary? Peek(ReadOnlySpan<byte> json)
    {
        if (json.StartsWith(Utf8Bom))
        {
            json = json[Utf8Bom.Length..];
        }

        var options = JsonDefaults.ReadOptions;
        var reader = new Utf8JsonReader(
            json, new JsonReaderOptions { AllowTrailingCommas = options.AllowTrailingCommas, CommentHandling = options.ReadCommentHandling });
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("A map file is a JSON object.");
        }

        int? version = null;
        int? width = null;
        int? height = null;
        var named = false;
        var painted = false;
        ScenarioRulesDocument? rules = null;
        IReadOnlyList<PlayerSlotDocument>? players = null;
        MapEventSet? events = null;
        var townOwners = new HashSet<int>();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var property = reader.GetString();
            reader.Read();
            switch (property?.ToLowerInvariant())
            {
                case "formatversion":
                    version = reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var number) ? number : -1;
                    break;
                case "width":
                    width = Int(ref reader, "width");
                    break;
                case "height":
                    height = Int(ref reader, "height");
                    break;
                case "name":
                    named = reader.TokenType == JsonTokenType.String ? true : throw new JsonException("The map's name is not text.");
                    break;
                case "terrain":
                    painted = reader.TokenType == JsonTokenType.StartArray ? true : throw new JsonException("The map's terrain is not a list.");
                    reader.Skip();
                    break;
                case "players":
                    players = JsonSerializer.Deserialize<IReadOnlyList<PlayerSlotDocument>>(ref reader, options);
                    break;
                case "rules":
                    rules = JsonSerializer.Deserialize<ScenarioRulesDocument>(ref reader, options);
                    break;
                case "events":
                    events = JsonSerializer.Deserialize<MapEventSet>(ref reader, options);
                    break;
                case "objects":
                    ReadTownOwners(ref reader, townOwners);
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        if (reader.TokenType != JsonTokenType.EndObject || reader.Read())
        {
            throw new JsonException("The map file goes on after its map.");
        }

        if (version is not { } known || known < MapDocument.CurrentFormatVersion)
        {
            return null;
        }

        if (!named || !painted || width is not { } w || height is not { } h)
        {
            throw new JsonException("The map file lacks its name, size or terrain.");
        }

        if (w is < 1 or > MapSizes.MaxDimension || h is < 1 or > MapSizes.MaxDimension)
        {
            throw new FormatException($"The map's size {w}×{h} is not a map size.");
        }

        players ??= [];
        if (players.Count > GameState.MaxPlayers)
        {
            throw new FormatException($"The map has {players.Count} players; a map has at most {GameState.MaxPlayers}.");
        }

        var humanWithoutTown = players.Select((p, i) => p.IsHuman && !townOwners.Contains(i)).Any(b => b);
        return new MapFileSummary(MapKinds.Of(rules?.Arena == true, rules?.Tournament == true, humanWithoutTown, events ?? MapEventSet.Empty), w, h);
    }

    /// <summary>A whole number as the map's reader takes it: a number, or one written as text (the web defaults read numbers from strings).</summary>
    private static int Int(ref Utf8JsonReader reader, string name) => reader.TokenType switch
    {
        JsonTokenType.Number when reader.TryGetInt32(out var value) => value,
        JsonTokenType.String when int.TryParse(reader.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) => value,
        _ => throw new JsonException($"The map's {name} is not a whole number."),
    };

    /// <summary>The owners of the towns among the map's objects, each object read only for its kind and owner.</summary>
    private static void ReadTownOwners(ref Utf8JsonReader reader, HashSet<int> owners)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return;
        }

        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("The map's objects are not a list.");
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("A map object is not a JSON object.");
            }

            string? kind = null;
            int? owner = null;
            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                var property = reader.GetString();
                reader.Read();
                if (property == "kind")
                {
                    kind = reader.TokenType == JsonTokenType.String ? reader.GetString() : throw new JsonException("A map object's kind is not text.");
                }
                else if (string.Equals(property, "owner", StringComparison.OrdinalIgnoreCase) && reader.TokenType != JsonTokenType.Null)
                {
                    owner = Int(ref reader, "town owner");
                }
                else
                {
                    reader.Skip();
                }
            }

            if (kind is null || !MapConverter.IsObjectKind(kind))
            {
                throw new JsonException($"A map object's kind '{kind}' is not known.");
            }

            if (kind == TownKind && owner is { } player)
            {
                owners.Add(player);
            }
        }
    }

    /// <summary>The town's kind in the map format (ADR-166).</summary>
    private const string TownKind = "town";
}
