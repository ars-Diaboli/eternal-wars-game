using System.Text;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Players;

namespace EternalWars.Core.Data.Maps;

/// <summary>Read and write the map layers independently of the scenario and its objects.</summary>
internal static class GroundDocument
{
    public static MapDocument ToDocument(AdventureMap map) => new()
    {
        Name = map.Name,
        Description = map.Description,
        Width = map.Width,
        Height = map.Height,
        Terrain = WriteLayer(map, p => TerrainCodes.ToCode(map.GetTerrain(p))),
        Roads = map.HasRoads ? WriteLayer(map, p => RoadCodes.ToCode(map.GetRoad(p))) : null,
        Rivers = map.HasRivers ? WriteLayer(map, p => RiverCodes.ToCode(map.GetRiver(p))) : null,
        Atmospheres = map.HasAtmospheres ? WriteAtmospheres(map).ToList() : null,
        Heights = map.HasGroundHeights ? WriteHeights(map) : null,
        StartZones = map.HasStartZones ? WriteLayer(map, p => map.GetStartZone(p) is { } owner ? (char)('0' + owner.Value) : '.') : null,
    };

    public static AdventureMap ToMap(MapDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.FormatVersion > MapDocument.CurrentFormatVersion)
        {
            throw new NotSupportedException(
                $"Map format v{document.FormatVersion} is newer than supported v{MapDocument.CurrentFormatVersion}.");
        }

        // A size or a level count no map has is the file's fault, not the caller's (ADR-526).
        if (document.Width is < 1 or > MapSizes.MaxDimension || document.Height is < 1 or > MapSizes.MaxDimension)
        {
            throw new FormatException($"The map's size {document.Width}×{document.Height} is not a map size (1 to {MapSizes.MaxDimension} each way).");
        }

        if (document.Terrain.Count is < 1 or > Domain.Scenarios.NewMapSettings.MaxLevels)
        {
            throw new FormatException($"The map has {document.Terrain.Count} levels; a map has 1 to {Domain.Scenarios.NewMapSettings.MaxLevels}.");
        }

        var map = new AdventureMap(document.Width, document.Height, document.Terrain.Count)
        {
            Name = document.Name,
            Description = document.Description,
        };
        ReadLayer(document, document.Terrain, "Terrain", (p, c) => map.SetTerrain(p, TerrainCodes.FromCode(c)));
        if (document.Roads is { } roads)
        {
            ReadLayer(document, roads, "Roads", (p, c) => map.SetRoad(p, RoadCodes.FromCode(c)));
        }

        if (document.Rivers is { } rivers)
        {
            ReadLayer(document, rivers, "Rivers", (p, c) => map.SetRiver(p, RiverCodes.FromCode(c)));
        }

        if (document.Heights is { } heights)
        {
            ReadHeights(document, heights, map);
        }

        if (document.StartZones is { } zones)
        {
            ReadLayer(document, zones, "StartZones", (p, c) => map.SetStartZone(p, c switch
            {
                '.' => null,
                >= '0' and <= '7' => new PlayerId(c - '0'),
                _ => throw new FormatException($"Unknown start zone code '{c}'."),
            }));
        }

        foreach (var run in document.Atmospheres ?? [])
        {
            if (run is null || run.Settings is null || !run.Settings.Valid() || run.Length < 1 ||
                !map.Contains(new MapPosition(run.X, run.Y, run.Level)) || run.Length > map.Width - run.X)
            {
                throw new FormatException("Invalid atmosphere run.");
            }

            for (var x = run.X; x < run.X + run.Length; x++)
            {
                var cell = new MapPosition(x, run.Y, run.Level);
                if (map.GetAtmosphere(cell) is not null)
                {
                    throw new FormatException("Overlapping atmosphere runs.");
                }

                map.SetAtmosphere(cell, run.Settings);
            }
        }

        return map;
    }

    private static IEnumerable<AtmosphereRun> WriteAtmospheres(AdventureMap map)
    {
        for (var level = 0; level < map.Levels; level++)
        {
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    if (map.GetAtmosphere(new MapPosition(x, y, level)) is not { } settings)
                    {
                        continue;
                    }

                    var start = x;
                    while (x + 1 < map.Width && map.GetAtmosphere(new MapPosition(x + 1, y, level)) == settings)
                    {
                        x++;
                    }

                    yield return new AtmosphereRun(level, start, y, x - start + 1, settings);
                }
            }
        }
    }

    private static List<IReadOnlyList<string>> WriteLayer(AdventureMap map, Func<MapPosition, char> code)
    {
        var levels = new List<IReadOnlyList<string>>(map.Levels);
        var row = new StringBuilder(map.Width);
        for (var level = 0; level < map.Levels; level++)
        {
            var rows = new List<string>(map.Height);
            for (var y = 0; y < map.Height; y++)
            {
                row.Clear();
                for (var x = 0; x < map.Width; x++)
                {
                    row.Append(code(new MapPosition(x, y, level)));
                }

                rows.Add(row.ToString());
            }

            levels.Add(rows);
        }

        return levels;
    }

    /// <summary>The corner grid (<see cref="MapDocument.Heights"/>): per level, <c>Height + 1</c> rows of <c>Width + 1</c> codes.</summary>
    internal static List<IReadOnlyList<string>> WriteHeights(AdventureMap map)
    {
        var levels = new List<IReadOnlyList<string>>(map.Levels);
        var row = new StringBuilder(map.Width + 1);
        for (var level = 0; level < map.Levels; level++)
        {
            var rows = new List<string>(map.Height + 1);
            for (var cy = 0; cy <= map.Height; cy++)
            {
                row.Clear();
                for (var cx = 0; cx <= map.Width; cx++)
                {
                    row.Append(HeightCodes.ToCode(map.GetCorner(level, cx, cy)));
                }

                rows.Add(row.ToString());
            }

            levels.Add(rows);
        }

        return levels;
    }

    private static void ReadHeights(MapDocument document, IReadOnlyList<IReadOnlyList<string>> layer, AdventureMap map)
    {
        if (layer.Count != document.Terrain.Count)
        {
            throw new FormatException($"Heights has {layer.Count} levels, expected {document.Terrain.Count}.");
        }

        for (var level = 0; level < layer.Count; level++)
        {
            var rows = layer[level];
            if (rows.Count != document.Height + 1)
            {
                throw new FormatException($"Heights level {level} has {rows.Count} rows, expected {document.Height + 1}.");
            }

            for (var cy = 0; cy < rows.Count; cy++)
            {
                if (rows[cy].Length != document.Width + 1)
                {
                    throw new FormatException($"Heights level {level}, row {cy} has {rows[cy].Length} corners, expected {document.Width + 1}.");
                }

                for (var cx = 0; cx < rows[cy].Length; cx++)
                {
                    map.SetCorner(level, cx, cy, HeightCodes.FromCode(rows[cy][cx]));
                }
            }
        }
    }

    private static void ReadLayer(
        MapDocument document, IReadOnlyList<IReadOnlyList<string>> layer, string name, Action<MapPosition, char> apply)
    {
        if (layer.Count != document.Terrain.Count)
        {
            throw new FormatException($"{name} has {layer.Count} levels, expected {document.Terrain.Count}.");
        }

        for (var level = 0; level < layer.Count; level++)
        {
            var rows = layer[level];
            if (rows.Count != document.Height)
            {
                throw new FormatException($"{name} level {level} has {rows.Count} rows, expected {document.Height}.");
            }

            for (var y = 0; y < rows.Count; y++)
            {
                if (rows[y].Length != document.Width)
                {
                    throw new FormatException($"{name} level {level}, row {y} has {rows[y].Length} tiles, expected {document.Width}.");
                }

                for (var x = 0; x < rows[y].Length; x++)
                {
                    apply(new MapPosition(x, y, level), rows[y][x]);
                }
            }
        }
    }
}
