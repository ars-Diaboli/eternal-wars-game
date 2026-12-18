using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// A shared landscape for one generation attempt (ADR-637). All stages see the same ridges, catchments and
/// woodland belts, including stages that run before any corner heights, rivers or trees have been placed.
/// </summary>
internal sealed class Geography
{
    internal readonly record struct Landform(int Rise, int Moisture, int ChannelCost)
    {
        public int Woods => Moisture - Math.Abs(Rise) / 2;

        public int Suitability(TerrainType terrain) => terrain switch
        {
            TerrainType.Rough or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Snow => Rise,
            TerrainType.ForestFloor or TerrainType.Grass => Woods,
            TerrainType.Swamp or TerrainType.ShallowWater or TerrainType.Ice => Moisture - Rise,
            TerrainType.Sand or TerrainType.Wasteland or TerrainType.Lava => -Moisture,
            _ => -Math.Abs(Rise),
        };
    }

    private readonly AdventureMap _map;
    private readonly Landform[] _land;

    public Geography(AdventureMap map, ZoneLayout layout, SeedStreams streams)
    {
        _map = map;
        _land = new Landform[map.Width * map.Height * map.Levels];
        var scale = Math.Clamp(layout.Size / 6, 10, 22);
        for (var level = 0; level < layout.Levels; level++)
        {
            ValueNoise Field(string name, int spacing) => new(streams.For(name, level), map.Width, map.Height, spacing);
            var hills = Field("uplands", scale);
            var folds = Field("folds", scale / 2);
            var rain = Field("rain", scale - 3);
            var channels = Field("channels", 4);
            // Average each orbit in integer units. Even a quarter-turn has no seam along its diagonal.
            var copies = MapTemplate.Order(layout.Symmetry);
            for (var y = 0; y < map.Height; y++)
            {
                for (var x = 0; x < map.Width; x++)
                {
                    var (u, v) = (x, y);
                    var (rise, moisture, channel) = (0, 0, 0);
                    for (var i = 0; i < copies; i++)
                    {
                        rise += (int)(64 * hills.At(u, v) + 32 * folds.At(u, v));
                        moisture += (int)(80 * rain.At(u, v));
                        channel += (int)(24 * channels.At(u, v));
                        (u, v) = ZoneLayout.Image(layout.Symmetry, u, v, layout.Size);
                    }

                    // Restore some of the contrast lost through averaging.
                    var divisor = copies == 4 ? 20 : copies == 2 ? 14 : 10;
                    rise = Math.Clamp(10 * rise / divisor, -96, 96);
                    moisture = Math.Clamp(10 * moisture / divisor - rise / 3, -96, 96);
                    _land[Index(new(x, y, level))] = new(rise, moisture, Math.Abs(10 * channel / divisor));
                }
            }
        }
    }

    private int Index(MapPosition p) => (p.Level * _map.Height + p.Y) * _map.Width + p.X;

    public Landform At(MapPosition p) => _land[Index(p)];

    // One eighth of a tile is 32 units here. Keep fractional grades when choosing a route.
    public int Height(MapPosition p) => 32 * ReliefTable.Of(_map.GetTerrain(p)).Base + At(p).Rise;

    /// <summary>Compare a bounded sample across the legal list, using the original roll as the offset and tie break.</summary>
    public static T Prefer<T>(List<T> candidates, int start, Func<T, int> score)
    {
        var samples = Math.Min(12, candidates.Count);
        var choice = candidates[start];
        var best = score(choice);
        for (var i = 1; i < samples; i++)
        {
            var at = candidates[(start + i * candidates.Count / samples) % candidates.Count];
            var value = score(at);
            if (value <= best) continue;
            (choice, best) = (at, value);
        }

        return choice;
    }

    /// <summary>Rank only sites that already fit. A level terrace for a town, woodland margins for a mill,
    /// mineral seams for mines and wet ground for mercury.</summary>
    public int Site(MapObjectDefinition definition, MapPosition topLeft)
    {
        var footprint = definition.Footprint;
        var (dx, dy) = footprint.VisitOffset;
        var door = topLeft.Offset(dx, dy);
        var land = At(door);
        var terrain = _map.GetTerrain(door);
        if (definition.Town.HasValue)
        {
            var low = int.MaxValue;
            var high = int.MinValue;
            foreach (var cell in footprint.OccupiedCells)
            {
                var height = Height(topLeft.Offset(cell.Dx, cell.Dy));
                low = Math.Min(low, height);
                high = Math.Max(high, height);
            }

            return -Math.Min(120, high - low) - Math.Abs(land.Rise) / 2;
        }

        return definition.Resource switch
        {
            ResourceType.Lumber => land.Woods + (terrain == TerrainType.ForestFloor ? 60 : 0),
            ResourceType.Mercury => land.Moisture - land.Rise / 2 + (terrain == TerrainType.Swamp ? 45 : 0),
            ResourceType.Sulfur when terrain is TerrainType.Lava or TerrainType.Wasteland => land.Rise + 60,
            _ => land.Rise + (terrain is TerrainType.Rough or TerrainType.RockyGround or TerrainType.Highlands
                or TerrainType.CoalMine or TerrainType.Subterranean ? 45 : 0),
        };
    }

    /// <summary>Keep ridges and channels in the final relief within the existing noise allowance.</summary>
    public double Corner(int level, int cx, int cy, double noise)
    {
        var (sum, count, river) = (0, 0, false);
        for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, _map.Height - 1); y++)
        {
            for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, _map.Width - 1); x++)
            {
                var p = new MapPosition(x, y, level);
                sum += At(p).Rise;
                count++;
                river |= _map.GetRiver(p) != RiverType.None;
            }
        }

        return Math.Clamp(sum / (count * 74.0) + noise * 0.34 - (river ? 0.45 : 0), -1.0, 1.0);
    }
}
