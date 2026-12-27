using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>Where the treasure stage puts a pile (<see cref="TreasurePlacer"/>): the pocket around a mouth, its seals, and the checks that it cuts no ground off.</summary>
public static partial class TreasurePlacer
{
    /// <summary>Where a pile goes: its mouth, each object's top-left, the tiles to seal and the spur to lay from the mouth.</summary>
    private sealed record PocketPlace(MapPosition Mouth, List<(MapPosition TopLeft, Orientation Facing)> Places, List<MapPosition> Seal, List<MapPosition> Way);

    /// <summary>
    /// The first pocket in the zone's order that takes the pile: mouths beside a path first (from the first of <paramref name="starts"/>), then
    /// any open tile a spur can join to the paths (from the second); in a zone without paths any open tile.
    /// </summary>
    private static PocketPlace? Pocket(GeneratedMap map, ZoneContext context, List<Part> parts, bool guarded, (int Near, int Any) starts)
    {
        var feature = Landscape.Preference(parts[0].Definition.Id);
        if (feature != Landscape.Feature.None && (feature != Landscape.Feature.Bank || map.Rivers.Count > 0)
            && SearchPocket(map, context, parts, guarded, starts, feature) is { } preferred)
        {
            return preferred;
        }

        return SearchPocket(map, context, parts, guarded, starts, Landscape.Feature.None);
    }

    private static PocketPlace? SearchPocket(GeneratedMap map, ZoneContext context, List<Part> parts, bool guarded,
        (int Near, int Any) starts, Landscape.Feature feature)
    {
        var order = context.Order;
        foreach (var besidePath in context.HasPaths ? new[] { true, false } : [false])
        {
            var start = besidePath ? starts.Near : starts.Any;
            for (var k = 0; k < order.Count; k++)
            {
                if (TryPocket(map, context, parts, guarded, besidePath, order[(start + k) % order.Count], feature) is { } pocket)
                {
                    return pocket;
                }
            }
        }

        return null;
    }

    private static PocketPlace? TryPocket(GeneratedMap map, ZoneContext context, List<Part> parts, bool guarded, bool besidePath,
        MapPosition mouth, Landscape.Feature feature)
    {
        if (!map.IsOpen(mouth) || map.IsKept(mouth) || context.NearMouth(mouth))
        {
            return null;
        }

        // In the first zone's frame, so a mirrored zone's pocket is the image.
        var around = new List<MapPosition>(8);
        foreach (var (dx, dy) in context.Frame.Around)
        {
            around.Add(mouth.Offset(dx, dy));
        }

        // No other entrance, guard or passage beside the mouth: its guard would stand over them.
        if (around.Any(p => map.CellAt(p) is FootprintCell.Visit or FootprintCell.Adjacent || map.IsPassage(p)) || besidePath != around.Any(map.IsPath))
        {
            return null;
        }

        // Seals stop once they have taken the zone's obstacle share: the guard on the mouth still guards every entrance, all beside it (Area).
        var seal = guarded && context.HasPaths && context.SealsLeft > 0;
        var taken = new HashSet<MapPosition>();
        var places = new List<(MapPosition TopLeft, Orientation Facing)>();
        var entrances = new List<MapPosition>();
        foreach (var part in parts)
        {
            if (PlaceBesideMouth(map, context, part.Definition, around, mouth, taken, feature, seal) is not { } site)
            {
                return null;
            }

            places.Add((site.TopLeft, site.Facing));
            entrances.Add(site.Entrance);
        }

        var sealed_ = new List<MapPosition>();
        if (seal)
        {
            // Each entrance's neighbours in their order, the first time each comes.
            var seen = new HashSet<MapPosition>();
            foreach (var entrance in entrances)
            {
                foreach (var (dx, dy) in Neighbours.Eight)
                {
                    var t = entrance.Offset(dx, dy);
                    if (t != mouth && !taken.Contains(t) && Sealable(map, context.Zone, t) && seen.Add(t))
                    {
                        sealed_.Add(t);
                    }
                }
            }
        }

        var shut = taken.Concat(sealed_).ToHashSet();
        if (!around.Any(t => !shut.Contains(t) && map.IsFree(t)) || !KeepsGroundWhole(map, context.Zone, shut))
        {
            return null; // the mouth keeps a way out, and the pocket cuts no ground off
        }

        var way = new List<MapPosition>();
        if (context.HasPaths && !besidePath)
        {
            shut.Add(mouth);
            if (ZonePaths.WayToPath(map, context.Frame, context.Zone, mouth, shut, context.Monsters) is not { } spur)
            {
                return null;
            }

            way = spur;
        }

        return new PocketPlace(mouth, places, sealed_, way);
    }

    // Test both facings around the same entrance. Choose the first from the shuffled mouth
    // in the original zone, reversing that choice where east and west trade places.
    private static (MapPosition TopLeft, Orientation Facing, MapPosition Entrance)? PlaceBesideMouth(
        GeneratedMap map, ZoneContext context, MapObjectDefinition definition, List<MapPosition> around, MapPosition mouth,
        HashSet<MapPosition> taken, Landscape.Feature feature, bool seal)
    {
        var facings = definition.CanMirror ? 2 : 1;
        var mirrorFirst = false;
        if (facings == 2)
        {
            var key = context.Frame.Key(mouth);
            var reversed = context.Frame.Key(mouth.Offset(1, 0)) < key;
            mirrorFirst = ((key & 1) != 0) ^ reversed;
        }

        foreach (var entrance in around)
        {
            for (var i = 0; i < facings; i++)
            {
                var facing = new Orientation(0, mirrored: i == 0 ? mirrorFirst : !mirrorFirst);
                var footprint = definition.Footprint.Oriented(facing);
                var (vx, vy) = footprint.VisitOffset;
                var topLeft = entrance.Offset(-vx, -vy);
                if (!Takes(map, context.Zone, footprint, topLeft, mouth, taken, feature)) continue;
                var cells = footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy)).ToList();
                if (seal && !SealsAround(map, context.Zone, entrance, mouth, taken, cells)) continue;

                taken.UnionWith(cells);
                return (topLeft, facing, entrance);
            }
        }

        return null;
    }

    /// <summary>
    /// Whether a pile object from <paramref name="topLeft"/> lies on the zone's open ground that nothing keeps open, off the mouth and the cells
    /// the pocket already takes.
    /// </summary>
    private static bool Takes(GeneratedMap map, int zone, Footprint footprint, MapPosition topLeft, MapPosition mouth,
        HashSet<MapPosition> taken, Landscape.Feature feature)
    {
        if (feature != Landscape.Feature.None && !map.Landscape.Beside(footprint, topLeft, feature)) return false;

        foreach (var (dx, dy, _) in footprint.OccupiedCells)
        {
            var c = topLeft.Offset(dx, dy);
            if (c == mouth || taken.Contains(c) || !InZone(map, zone, c) || !map.IsOpen(c) || ObstacleFiller.Kept(map, c))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether every neighbour of a pile object's <paramref name="entrance"/> is closed or can be sealed: the mouth, a cell the pocket takes, a
    /// closed tile or one scenery may seal.
    /// </summary>
    private static bool SealsAround(GeneratedMap map, int zone, MapPosition entrance, MapPosition mouth, HashSet<MapPosition> taken, List<MapPosition> cells)
    {
        foreach (var (dx, dy) in Neighbours.Eight)
        {
            var t = entrance.Offset(dx, dy);
            if (!(t == mouth || taken.Contains(t) || cells.Contains(t) || Closed(map, t) || Sealable(map, zone, t)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>How far around a pocket <see cref="KeepsGroundWhole"/> looks.</summary>
    private const int WholeMargin = 4;

    /// <summary>
    /// Whether shutting <paramref name="shut"/> (a pile's objects and seals) keeps the zone's open ground in one piece: any two free tiles beside
    /// them that the free ground within <see cref="WholeMargin"/> tiles of the pocket joined before are still joined there (a stricter test than
    /// over the whole zone, and a cheap one).
    /// </summary>
    private static bool KeepsGroundWhole(GeneratedMap map, int zone, HashSet<MapPosition> shut)
    {
        // The free tiles of the zone beside the pocket, each once, and the pocket's bounds, in one walk.
        var ring = new List<MapPosition>();
        var inRing = new HashSet<MapPosition>();
        var (minX, maxX, minY, maxY, minLevel, maxLevel) = (int.MaxValue, int.MinValue, int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
        foreach (var tile in shut)
        {
            (minX, maxX, minY, maxY) = (Math.Min(minX, tile.X), Math.Max(maxX, tile.X), Math.Min(minY, tile.Y), Math.Max(maxY, tile.Y));
            (minLevel, maxLevel) = (Math.Min(minLevel, tile.Level), Math.Max(maxLevel, tile.Level));
            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var t = tile.Offset(dx, dy);
                if (!shut.Contains(t) && InZone(map, zone, t) && map.IsFree(t) && inRing.Add(t))
                {
                    ring.Add(t);
                }
            }
        }

        if (ring.Count <= 1)
        {
            return true;
        }

        // The ground within the margin, once: 0 closed, 1 open before the pocket only (its own tiles), 2 open before and after.
        (minX, maxX, minY, maxY) = (minX - WholeMargin, maxX + WholeMargin, minY - WholeMargin, maxY + WholeMargin);
        var box = new Box(minX, minY, minLevel, maxX - minX + 1, maxY - minY + 1);
        var ground = new byte[box.Width * box.Height * (maxLevel - minLevel + 1)];
        for (var level = minLevel; level <= maxLevel; level++)
        {
            for (var y = minY; y <= maxY; y++)
            {
                for (var x = minX; x <= maxX; x++)
                {
                    var tile = new MapPosition(x, y, level);
                    if (InZone(map, zone, tile) && map.IsFree(tile))
                    {
                        ground[box.Of(tile)] = shut.Contains(tile) ? (byte)1 : (byte)2;
                    }
                }
            }
        }

        // Any two tiles of the ring the ground joined before are still joined after.
        var starts = new int[ring.Count];
        for (var i = 0; i < ring.Count; i++)
        {
            starts[i] = box.Of(ring[i]);
        }

        var before = Pieces(starts, ground, 1, box);
        var after = Pieces(starts, ground, 2, box);
        var joined = new Dictionary<int, int>();
        for (var i = 0; i < ring.Count; i++)
        {
            if (!joined.TryAdd(before[i], after[i]) && joined[before[i]] != after[i])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The tiles <see cref="KeepsGroundWhole"/> looks at, from a corner: a tile's number in them, level by level, row by row.</summary>
    private readonly record struct Box(int X, int Y, int Level, int Width, int Height)
    {
        public int Of(MapPosition t) => (((((t.Level - Level) * Height) + t.Y - Y) * Width) + t.X) - X;
    }

    /// <summary>
    /// Which piece of the ground (8 ways on a level, over the tiles whose <paramref name="ground"/> is at least <paramref name="open"/>) each of
    /// the tiles numbered <paramref name="starts"/> in the <paramref name="box"/> is in, as a number per tile.
    /// </summary>
    private static int[] Pieces(int[] starts, byte[] ground, byte open, Box box)
    {
        var piece = new int[ground.Length];
        var result = new int[starts.Length];
        var stack = new Stack<int>();
        var pieces = 0;
        var plane = box.Width * box.Height;
        for (var i = 0; i < starts.Length; i++)
        {
            var start = starts[i];
            if (piece[start] == 0)
            {
                piece[start] = ++pieces;
                stack.Push(start);
                while (stack.TryPop(out var at))
                {
                    var (level, x, y) = (at / plane, at % box.Width, at % plane / box.Width);
                    foreach (var (dx, dy) in Neighbours.Eight)
                    {
                        var (nx, ny) = (x + dx, y + dy);
                        var n = (level * plane) + (ny * box.Width) + nx;
                        if ((uint)nx < (uint)box.Width && (uint)ny < (uint)box.Height && piece[n] == 0 && ground[n] >= open)
                        {
                            piece[n] = pieces;
                            stack.Push(n);
                        }
                    }
                }
            }

            result[i] = piece[start];
        }

        return result;
    }

    /// <summary>Whether no hero can step onto the tile: off the map, impassable ground, or an object's blocked cell.</summary>
    private static bool Closed(GeneratedMap map, MapPosition tile) =>
        !map.Map.Contains(tile) || (!map.IsFree(tile) && map.CellAt(tile) is null or FootprintCell.Blocked);

    /// <summary>Whether scenery may seal the tile: the zone's open ground that nothing keeps open.</summary>
    private static bool Sealable(GeneratedMap map, int zone, MapPosition tile) => InZone(map, zone, tile) && map.IsOpen(tile) && !ObstacleFiller.Kept(map, tile);
}
