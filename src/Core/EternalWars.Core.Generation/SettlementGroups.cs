using System.Text.Json;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

/// <summary>Fit the scenery of authored stamps to existing sites before ordinary obstacle scatter.</summary>
internal sealed class SettlementGroups
{
    private readonly record struct Accent(string Id, int X, int Y);
    private readonly record struct Site(MapPosition At, string Layout);
    private static readonly Dictionary<string, Accent[]> Layouts = ReadLayouts();
    private readonly Dictionary<int, List<Site>> _sites = [];
    private readonly GeneratedMap _map;
    private readonly SeedStreams _streams;

    public SettlementGroups(GeneratedMap map, SeedStreams streams)
    {
        _map = map;
        _streams = streams;
        foreach (var item in map.Objects)
        {
            var layout = item switch
            {
                Mine mine => mine.Resource == ResourceType.Lumber ? "lodge" : "quarry",
                Town or Marketplace or MapTavern or CreatureDwelling => Village(item.VisitPosition),
                Obelisk => "civilization",
                Shrine => "sanctuary",
                ResourceProvider when item.Definition.Id == BuiltInMapObjects.WaterWheel => "riverside",
                _ => null,
            };
            if (layout != null) Add(item.VisitPosition, layout);
        }

        // Stable order even when the road set is built in a different traversal order.
        var random = streams.For("roadside");
        foreach (var road in map.Roads.OrderBy(map.TileIndex))
        {
            if (random.Next(16) != 0) continue;
            Add(road, random.Next(4) switch
            {
                0 => "haunted",
                1 => "civilization",
                _ => Village(road),
            });
        }
    }

    private string Village(MapPosition p) => _map.Map.GetTerrain(p) switch
    {
        TerrainType.Sand or TerrainType.Wasteland => "caravan",
        TerrainType.Swamp => "marsh",
        TerrainType.Snow or TerrainType.Ice => "expedition",
        TerrainType.CursedLands => "haunted",
        TerrainType.Lava => "fortress",
        TerrainType.ForestFloor => "lodge",
        TerrainType.Beach => "cove",
        TerrainType.Highlands or TerrainType.Subterranean => "quarry",
        _ => "riverside",
    };

    private void Add(MapPosition p, string layout)
    {
        var zone = _map.Layout.ZoneAt(p.X, p.Y, p.Level);
        if (!_sites.TryGetValue(zone, out var list)) _sites.Add(zone, list = []);
        list.Add(new Site(p, layout));
    }

    public int Place(int zone, int budget, SceneryPieces scenery, SceneryNeighbourhood near, List<Scenery> pieces, HashSet<MapPosition> free)
    {
        if (budget < 2 || !_sites.TryGetValue(zone, out var sites)) return 0;
        var random = _streams.For("settlement-groups", zone);
        var used = 0;
        Func<MapPosition, bool> open = free.Contains;
        Func<MapPosition, TerrainType> terrain = _map.Map.GetTerrain;
        var centres = new List<MapPosition>();
        var plan = new List<(SceneryPieces.Piece Piece, MapPosition Top, MapPosition[] Cells)>();
        foreach (var (centre, layout) in sites)
        {
            if (budget - used < 2 || centres.Count >= 4) break;
            if (centres.Any(p => Math.Max(Math.Abs(p.X - centre.X), Math.Abs(p.Y - centre.Y)) < 9)) continue;
            var flip = random.Next(2) == 0 ? 1 : -1;
            var cost = 0;
            plan.Clear();
            foreach (var accent in Layouts[layout])
            {
                if (!_map.Content.Objects.TryGet(accent.Id, out var def) ||
                    MapLayers.Of(def.Kind) != MapLayer.Scenery || WaterBodies.IsWater(def)) continue;
                var piece = scenery.Of(def);
                if (piece.Count + cost > Math.Min(18, budget - used)) continue;
                var reserved = 0;
                foreach (var entry in plan)
                {
                    if (entry.Piece.Kind == piece.Kind) reserved++;
                }

                if (!near.Allows(piece.Kind, reserved)) continue;
                var desired = centre.Offset(accent.X * flip, accent.Y);
                foreach (var (dx, dy) in Nudges)
                {
                    var anchor = desired.Offset(dx, dy);
                    if (!piece.Fits(anchor, open, terrain)) continue;
                    var top = piece.TopLeft(anchor);
                    var cells = SceneryPlacer.Cells(def, top).ToArray();
                    free.ExceptWith(cells);
                    plan.Add((piece, top, cells));
                    cost += piece.Count;
                    break;
                }

                if (plan.Count == 5) break;
            }

            // Incomplete groups leave all their cells available to the regular fill.
            if (plan.Count < 2 || !plan.Any(a => a.Piece.Kind is "hamlet" or "farmyard" or "relic" or "ruins" or "outcrop" or "mountain" or "graveyard" or "ice-ridge" or "volcano"))
            {
                foreach (var entry in plan) free.UnionWith(entry.Cells);
                continue;
            }

            foreach (var (piece, top, cells) in plan)
            {
                pieces.Add(_map.Add(new Scenery(_map.NextId(), piece.Definition, top)));
                near.Add(piece.Kind, cells);
            }

            centres.Add(centre);
            used += cost;
        }

        return used;
    }

    private static readonly (int X, int Y)[] Nudges = [(0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)];

    // Only the embedded catalog is read. The first strategic object is the origin.
    private static Dictionary<string, Accent[]> ReadLayouts()
    {
        var assembly = typeof(SettlementGroups).Assembly;
        var result = new Dictionary<string, Accent[]>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("Composition.", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var document = JsonDocument.Parse(stream);
            var objects = document.RootElement.GetProperty("objects");
            var origin = objects[0];
            var x = origin.GetProperty("x").GetInt32();
            var y = origin.GetProperty("y").GetInt32();
            result.Add(name["Composition.".Length..^".ewstamp.json".Length],
                [.. objects.EnumerateArray().Where(o => o.GetProperty("kind").GetString() == "scenery").Select(o =>
                    new Accent(o.GetProperty("definition").GetString()!, o.GetProperty("x").GetInt32() - x, o.GetProperty("y").GetInt32() - y))]);
        }

        return result;
    }
}
