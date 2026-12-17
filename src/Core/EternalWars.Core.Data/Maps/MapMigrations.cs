using System.Text.Json;
using System.Text.Json.Nodes;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Data.Maps;

/// <summary>One step that upgrades an older map file's raw JSON (ADR-174); it runs on every file older than <see cref="Version"/>.</summary>
internal interface IMapMigration
{
    /// <summary>The format version that made the change this step upgrades to.</summary>
    int Version { get; }

    void Apply(JsonObject map);
}

/// <summary>
/// Upgrades an older map file's JSON to the current format before it is read (ADR-174), so <see cref="MapDocument"/> and <see cref="MapConverter"/>
/// know only the current format. A version that only added fields needs no step: its files read as they are. A file of the current version is read
/// as it is, without the upgrade's parse.
/// </summary>
internal static class MapMigrations
{
    /// <summary>The version of a map file that does not say which it is: the first, so every step applies to it.</summary>
    public const int UnversionedFormatVersion = 1;

    /// <summary>The steps, oldest first.</summary>
    public static IReadOnlyList<IMapMigration> Steps { get; } = [new SkillsReplaceTactics(), new GuardModePerMonster(), new RuinsAreTheCrypt(), new HeightsFromTerrain(), new DifficultyNamedHoMM3sWay(), new OlderSceneryIsNotTurned(), new ShallowWaterUnderTheSurface(), new OutsideMineEntrances()];

    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// The JSON upgraded to the current format, with the map at the root or at the root's <paramref name="mapProperty"/> (a saved game's map);
    /// null when it needs no upgrade, or is no map at all (the reader then says why).
    /// </summary>
    public static JsonNode? Upgrade(string json, string? mapProperty = null)
    {
        int version;
        try
        {
            using var file = JsonDocument.Parse(json);
            var map = mapProperty is null ? file.RootElement : Property(file.RootElement, mapProperty);
            version = map is { } element ? VersionOf(element) : MapDocument.CurrentFormatVersion;
        }
        catch (JsonException)
        {
            return null;
        }

        if (version >= MapDocument.CurrentFormatVersion)
        {
            return null;
        }

        var root = JsonNode.Parse(json, NodeOptions)!.AsObject();
        Upgrade(mapProperty is null ? root : root[mapProperty]!.AsObject(), version);
        return root;
    }

    /// <summary>Runs every step newer than <paramref name="version"/> on the map, which is then of the current version.</summary>
    public static void Upgrade(JsonObject map, int version)
    {
        foreach (var step in Steps.Where(s => s.Version > version))
        {
            step.Apply(map);
        }

        map["formatVersion"] = MapDocument.CurrentFormatVersion;
    }

    /// <summary>The version a map's JSON says it is in; one that names none is the first. Anything unreadable counts as current, for the reader to refuse.</summary>
    private static int VersionOf(JsonElement map)
    {
        if (map.ValueKind != JsonValueKind.Object)
        {
            return MapDocument.CurrentFormatVersion;
        }

        return Property(map, "formatVersion") is not { } version ? UnversionedFormatVersion
            : version.ValueKind == JsonValueKind.Number && version.TryGetInt32(out var number) ? number
            : MapDocument.CurrentFormatVersion;
    }

    /// <summary>A property of an object, matched without case like the reader does.</summary>
    private static JsonElement? Property(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        return null;
    }

    private static IEnumerable<JsonObject> Items(JsonObject map, string name) => (map[name] as JsonArray ?? []).OfType<JsonObject>();

    private static bool IsKind(JsonObject mapObject, string kind) => mapObject["kind"] is JsonValue value && value.TryGetValue<string>(out var name) && name == kind;

    /// <summary>v52 (ADR-599). Preserve a tight site's original six cells if its new entrance is unavailable.</summary>
    private sealed class OutsideMineEntrances : IMapMigration
    {
        public int Version => 52;

        public void Apply(JsonObject map)
        {
            if (map["terrain"] is not JsonArray levels || !Items(map, "objects").Any(o => IsKind(o, "mine") || IsKind(o, "deposit")))
            {
                return;
            }

            var occupied = new HashSet<MapPosition>();
            var sites = new List<(JsonObject Site, MapPosition Origin)>();
            var heroes = Items(map, "heroes").Select(Position).ToHashSet();
            foreach (var item in Items(map, "objects"))
            {
                if (item["definition"] is not JsonValue id || !id.TryGetValue<string>(out var name)
                    || !MapObjectCatalog.Default.TryGet(name, out var definition))
                {
                    continue;
                }

                var origin = Position(item);
                var shape = definition.Footprint;
                if (shape == BuiltInMapObjects.MineFootprint)
                {
                    sites.Add((item, origin));
                    shape = BuiltInMapObjects.CompactMineFootprint;
                }
                else if (IsKind(item, "scenery") && Number(item, "turns") is >= 0 and <= 3)
                {
                    shape = shape.Oriented(new Orientation(Number(item, "turns"), item["mirrored"] is JsonValue mirror && mirror.TryGetValue<bool>(out var on) && on));
                }

                foreach (var (x, y, _) in shape.OccupiedCells)
                {
                    occupied.Add(origin.Offset(x, y));
                }
            }

            foreach (var (site, origin) in sites)
            {
                var visit = origin.Offset(1, 2);
                if (!heroes.Contains(origin.Offset(1, 1)) && !heroes.Contains(visit) && !occupied.Contains(visit)
                    && (uint)visit.Level < levels.Count && levels[visit.Level] is JsonArray rows && (uint)visit.Y < rows.Count
                    && rows[visit.Y] is JsonValue row && row.TryGetValue<string>(out var line) && (uint)visit.X < line.Length
                    && TerrainCodes.TryFromCode(line[visit.X], out var terrain) && TerrainCatalog.Default.IsPassable(terrain))
                {
                    occupied.Add(visit);
                    continue;
                }

                // Keep the old entrance by extending the building one row north where there is room.
                var back = new[] { origin.Offset(0, -1), origin.Offset(1, -1), origin.Offset(2, -1) };
                if (origin.Y > 0 && back.All(p => !occupied.Contains(p) && !heroes.Contains(p)))
                {
                    site["y"] = origin.Y - 1;
                    occupied.UnionWith(back);
                }
                else
                {
                    site["compact"] = true;
                }
            }
        }

        private static int Number(JsonObject item, string key) =>
            item[key] is JsonValue value && value.TryGetValue<int>(out var n) ? n : 0;

        private static MapPosition Position(JsonObject item) => new(Number(item, "x"), Number(item, "y"), Number(item, "level"));
    }

    /// <summary>v5 (ADR-048): a hero's skill levels (<c>skills</c>) replace v4's <c>tactics</c>, which becomes its Tactics level.</summary>
    private sealed class SkillsReplaceTactics : IMapMigration
    {
        public int Version => 5;

        public void Apply(JsonObject map)
        {
            foreach (var hero in Items(map, "heroes"))
            {
                var tactics = hero["tactics"];
                hero.Remove("tactics");
                if (hero["skills"] is null && tactics?.Deserialize<SkillLevel>(JsonDefaults.Options) is not (null or SkillLevel.None))
                {
                    hero["skills"] = new JsonObject { [BuiltInSkills.Tactics] = tactics };
                }
            }
        }
    }

    /// <summary>v13 (ADR-065): each monster has its own guard <c>mode</c>; v4–v12's map-wide <c>guardMode</c> becomes that of every monster without one.</summary>
    private sealed class GuardModePerMonster : IMapMigration
    {
        public int Version => 13;

        public void Apply(JsonObject map)
        {
            var mode = map["guardMode"];
            map.Remove("guardMode");
            if (mode is null)
            {
                return;
            }

            foreach (var monster in Items(map, "objects").Where(o => IsKind(o, "monster") && o["mode"] is null))
            {
                monster["mode"] = mode.DeepClone();
            }
        }
    }

    /// <summary>v23 (ADR-070): the undead creature bank <c>bank.ruins</c> is <c>bank.crypt</c>.</summary>
    private sealed class RuinsAreTheCrypt : IMapMigration
    {
        public int Version => 23;

        public void Apply(JsonObject map)
        {
            foreach (var bank in Items(map, "objects").Where(o => o["definition"] is JsonValue value && value.TryGetValue<string>(out var id) && id == "bank.ruins"))
            {
                bank["definition"] = "bank.crypt";
            }
        }
    }

    /// <summary>
    /// v39 (ADR-182 j): the ground has a height per tile corner; an older map gets its terrain's (<see cref="ReliefShaper.FromTerrain(AdventureMap, Func{MapPosition, bool}?)"/>:
    /// blended, no noise). A map whose size or terrain cannot be read, or is no map's (ADR-526), is left for the reader to refuse.
    /// </summary>
    private sealed class HeightsFromTerrain : IMapMigration
    {
        public int Version => 39;

        public void Apply(JsonObject map)
        {
            if (map["width"] is not JsonValue widthValue || !widthValue.TryGetValue<int>(out var width) || width is < 1 or > MapSizes.MaxDimension
                || map["height"] is not JsonValue heightValue || !heightValue.TryGetValue<int>(out var height) || height is < 1 or > MapSizes.MaxDimension
                || map["terrain"] is not JsonArray { Count: > 0 and <= Domain.Scenarios.NewMapSettings.MaxLevels } levels)
            {
                return;
            }

            var ground = new AdventureMap(width, height, levels.Count);
            for (var level = 0; level < levels.Count; level++)
            {
                if (levels[level] is not JsonArray rows || rows.Count != height)
                {
                    return;
                }

                for (var y = 0; y < height; y++)
                {
                    if (rows[y] is not JsonValue value || !value.TryGetValue<string>(out var row) || row.Length != width)
                    {
                        return;
                    }

                    for (var x = 0; x < width; x++)
                    {
                        if (!TerrainCodes.TryFromCode(row[x], out var terrain))
                        {
                            return;
                        }

                        ground.SetTerrain(new MapPosition(x, y, level), terrain);
                    }
                }
            }

            ReliefShaper.FromTerrain(ground);
            map["heights"] = new JsonArray([.. GroundDocument.WriteHeights(ground).Select(l => (JsonNode)new JsonArray([.. l.Select(r => (JsonNode)JsonValue.Create(r))]))]);
        }
    }

    /// <summary>
    /// v48 (ADR-478): water has a surface at the sea level, and shallow water's bed lies under it. In an older map a corner with only water round
    /// it, some of it shallow, was stored at the sea level or above (shallow water was walkable ground, 0–0.25 cell); it moves to shallow
    /// water's bed (<see cref="ReliefTable"/>), so the water shows over it. Every other corner keeps its height (cliffs and deep beds an older map
    /// lacks come with "Heights from terrain" in the editor). A map without heights, or whose layers cannot be read, is left as it is.
    /// </summary>
    private sealed class ShallowWaterUnderTheSurface : IMapMigration
    {
        public int Version => 48;

        public void Apply(JsonObject map)
        {
            if (map["terrain"] is not JsonArray terrainLevels || map["heights"] is not JsonArray heightLevels || terrainLevels.Count != heightLevels.Count)
            {
                return;
            }

            var bed = HeightCodes.ToCode(ReliefTable.Of(TerrainType.ShallowWater).Base);
            for (var level = 0; level < terrainLevels.Count; level++)
            {
                if (Rows(terrainLevels[level]) is not { Count: > 0 } terrain || Rows(heightLevels[level]) is not { } heights
                    || heights.Count != terrain.Count + 1 || heights.Any(r => r.Length != terrain[0].Length + 1) || terrain.Any(r => r.Length != terrain[0].Length))
                {
                    continue;
                }

                var (width, height) = (terrain[0].Length, terrain.Count);
                var rows = heights.Select(r => r.ToCharArray()).ToList();
                for (var cy = 0; cy <= height; cy++)
                {
                    for (var cx = 0; cx <= width; cx++)
                    {
                        var (water, shallow) = (true, false);
                        for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, height - 1); y++)
                        {
                            for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, width - 1); x++)
                            {
                                var known = TerrainCodes.TryFromCode(terrain[y][x], out var kind);
                                water &= known && kind is TerrainType.Water or TerrainType.ShallowWater;
                                shallow |= known && kind == TerrainType.ShallowWater;
                            }
                        }

                        if (water && shallow && HeightCodes.FromCode(rows[cy][cx]) >= ReliefLimits.SeaLevel)
                        {
                            rows[cy][cx] = bed;
                        }
                    }
                }

                heightLevels[level] = new JsonArray([.. rows.Select(r => (JsonNode)JsonValue.Create(new string(r)))]);
            }
        }

        private static List<string>? Rows(JsonNode? level)
        {
            if (level is not JsonArray rows)
            {
                return null;
            }

            var result = new List<string>();
            foreach (var row in rows)
            {
                if (row is not JsonValue value || !value.TryGetValue<string>(out var text))
                {
                    return null;
                }

                result.Add(text);
            }

            return result;
        }
    }

    /// <summary>
    /// v43 (ADR-252): scenery says how it lies (<c>turns</c>, <c>mirrored</c>). Older scenery lies as its definition draws it, whatever an
    /// older file wrote under those names: the reader ignored them then, so they mean nothing now.
    /// </summary>
    private sealed class OlderSceneryIsNotTurned : IMapMigration
    {
        public int Version => 43;

        public void Apply(JsonObject map)
        {
            foreach (var scenery in Items(map, "objects").Where(o => IsKind(o, "scenery")))
            {
                scenery.Remove("turns");
                scenery.Remove("mirrored");
            }
        }
    }

    /// <summary>v41 (ADR-225): the map's difficulty (<c>rules.difficulty</c>) is named HoMM3's way, the old names one step up (Beginner → Easy … Expert → Master).</summary>
    private sealed class DifficultyNamedHoMM3sWay : IMapMigration
    {
        public int Version => 41;

        public void Apply(JsonObject map)
        {
            if (map["rules"] is JsonObject rules)
            {
                DifficultyNames.Upgrade(rules, "difficulty");
            }
        }
    }
}
