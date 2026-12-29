using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>Keep small working props near the activity that explains them (ADR-813).</summary>
public static class RuralScenery
{
    public const string Oven = "scenery.hamlet.village-oven";
    public const string Rick = "scenery.farmyard.straw-rick";

    public static bool Supports(string prop, MapObjectDefinition building)
    {
        if (prop is not (Oven or Rick)) return false;
        var id = building.Id;
        if (id is BuiltInMapObjects.Windmill or BuiltInMapObjects.WaterWheel
            or "scenery.hamlet.post-windmill" or "scenery.hamlet.brook-mill" or "scenery.hamlet.reed-farmstead"
            or "scenery.hamlet.raised-granary") return true;
        if (prop == Rick)
            return id is "scenery.hamlet.hay-barn" or "scenery.hamlet.open-hayloft" or "scenery.farmyard.hay-hurdle"
                or "scenery.farmyard.harvest-wheat" or "scenery.farmyard.harvest-stubble" or "scenery.farmyard.harvest-stooks"
                or "scenery.farmyard.authored-verge-wattle" or "scenery.farmyard.authored-verge-hurdle"
                || id.StartsWith("scenery.farmyard.authored-cropland-", StringComparison.Ordinal);

        return building.Town != null || id == BuiltInMapObjects.Marketplace
            || id is "scenery.hamlet.hearth-cottage" or "scenery.hamlet.weaver-house" or "scenery.hamlet.alpine-home"
                or "scenery.hamlet.clay-house" or "scenery.hamlet.turf-longhouse" or "scenery.hamlet.oak-longhall"
                or "scenery.hamlet.corbel-huts" or "scenery.hamlet.dyer-cottage" or "scenery.hamlet.fisher-stilts"
                or "scenery.farmyard.harvest-kitchen-garden";
    }

    /// <summary>Run after mirrored zones and treasure seals have settled. Exchange only identical
    /// footprints in the same zone, keeping object ids, paths, density and the random streams intact.</summary>
    internal static void Arrange(GeneratedMap map)
    {
        foreach (var prop in new[] { Oven, Rick })
        {
            var props = map.Objects.OfType<Scenery>().Where(s => s.Definition.Id == prop).ToArray();
            if (props.Length == 0) continue;
            var support = map.Objects.Where(o => Supports(prop, o.Definition))
                .SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToArray();
            var gates = map.Objects.Where(o => o.Definition.Town != null).Select(o => o.VisitPosition).ToArray();
            var yards = new List<MapPosition>();
            var reach = prop == Oven ? 4 : 3;
            int Distance(Scenery s)
            {
                var best = int.MaxValue;
                foreach (var (cell, _) in s.OccupiedCells())
                {
                    foreach (var p in support)
                    {
                        if (cell.Level == p.Level) best = Math.Min(best, Gap(cell, p));
                    }
                }

                return best;
            }

            bool Clear(Scenery s) => !s.OccupiedCells().Any(c => gates.Any(p => p.Level == c.Position.Level && Gap(p, c.Position) <= 1));
            bool Separate(MapPosition at) => !yards.Any(p => p.Level == at.Level && Gap(p, at) < 6);
            bool Suits(Scenery s, MapObjectDefinition def) => s.OccupiedCells().All(c => def.Terrains.Contains(map.Map.GetTerrain(c.Position)));
            int Zone(MapPosition p) => map.Layout.ZoneAt(p.X, p.Y, p.Level);

            var candidates = map.Objects.OfType<Scenery>()
                .Where(s => s.Definition.Id is "scenery.bush.small" or "scenery.rock.small" or "scenery.bush.row" or "scenery.rock.medium")
                .Where(s => s.Definition.Footprint.OccupiedCells.SequenceEqual(props[0].Definition.Footprint.OccupiedCells)
                    && Suits(s, props[0].Definition) && Clear(s))
                .Select(s => (Piece: s, Distance: Distance(s))).Where(x => x.Distance <= reach)
                .OrderBy(x => x.Distance).Select(x => x.Piece).ToList();

            // Keep the best existing yards first. Never put a second oven across the lane.
            foreach (var piece in props.OrderBy(Distance))
            {
                var at = piece.Position;
                if (Distance(piece) <= reach && Clear(piece) && Separate(at))
                {
                    yards.Add(at);
                    continue;
                }

                var spot = candidates.FirstOrDefault(s => s.Position.Level == at.Level && Zone(s.Position) == Zone(at)
                    && Separate(s.Position) && Suits(piece, s.Definition));
                if (spot != null)
                {
                    map.Exchange(spot, new Scenery(spot.Id, piece.Definition, spot.Position, spot.Orientation));
                    map.Exchange(piece, new Scenery(piece.Id, spot.Definition, at, piece.Orientation));
                    yards.Add(spot.Position);
                    candidates.Remove(spot);
                    continue;
                }

                var alternatives = prop == Oven ? new[] { "scenery.bush.row", "scenery.rock.medium" }
                    : new[] { "scenery.bush.small", "scenery.outcrop.granite-erratic" };
                foreach (var id in alternatives)
                {
                    if (!map.Content.Objects.TryGet(id, out var natural) || !Suits(piece, natural)) continue;
                    map.Exchange(piece, new Scenery(piece.Id, natural, at, piece.Orientation));
                    break;
                }
            }
        }
    }

    private static int Gap(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
