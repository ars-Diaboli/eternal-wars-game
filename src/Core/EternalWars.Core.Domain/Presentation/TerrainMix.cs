using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// The terrains round a point of the map, each as a share of the tiles near it (nearer tiles weigh more): what the camera looks at, for the
/// colour grade and the ambient sound (ADR-486, ADR-488). Looks only. Tiles off the map are left out; a point with none near gives no shares.
/// </summary>
public sealed class TerrainMix
{
    private readonly Dictionary<TerrainType, float> _shares;

    private TerrainMix(Dictionary<TerrainType, float> shares, int level) => (_shares, Level) = (shares, level);

    /// <summary>The level the point lies on (the underground has its own grade and sound).</summary>
    public int Level { get; }

    /// <summary>Each terrain's share, together 1 (or nothing).</summary>
    public IReadOnlyDictionary<TerrainType, float> Shares => _shares;

    /// <summary>The share of <paramref name="terrain"/>.</summary>
    public float this[TerrainType terrain] => _shares.GetValueOrDefault(terrain);

    /// <summary>
    /// The terrains within <paramref name="radius"/> tiles of (<paramref name="x"/>, <paramref name="y"/>) on <paramref name="level"/>, sampled
    /// every <paramref name="step"/> tiles; only the tiles <paramref name="known"/> allows (the viewer's explored ones: the sound and the colour
    /// never tell what the fog hides), all when null.
    /// </summary>
    public static TerrainMix Around(AdventureMap map, int level, float x, float y, int radius = 8, int step = 2, Func<MapPosition, bool>? known = null)
    {
        var shares = new Dictionary<TerrainType, float>();
        var total = 0f;
        var (cx, cy) = ((int)MathF.Round(x), (int)MathF.Round(y));
        for (var dy = -radius; dy <= radius; dy += step)
        {
            for (var dx = -radius; dx <= radius; dx += step)
            {
                var distance = MathF.Sqrt((dx * dx) + (dy * dy));
                if (distance > radius)
                {
                    continue;
                }

                var at = new MapPosition(cx + dx, cy + dy, level);
                if (!map.Contains(at) || (known is not null && !known(at)))
                {
                    continue;
                }

                var weight = 1f - (0.6f * distance / radius);
                var terrain = map.GetTerrain(at);
                shares[terrain] = shares.GetValueOrDefault(terrain) + weight;
                total += weight;
            }
        }

        if (total > 0f)
        {
            foreach (var terrain in shares.Keys.ToList())
            {
                shares[terrain] /= total;
            }
        }

        return new(shares, level);
    }

    /// <summary>A mix of given shares (tests, and a level drawn whole in one terrain).</summary>
    public static TerrainMix Of(int level, params (TerrainType Terrain, float Share)[] shares)
    {
        var total = shares.Sum(s => s.Share);
        return new(shares.GroupBy(s => s.Terrain).ToDictionary(g => g.Key, g => total > 0 ? g.Sum(s => s.Share) / total : 0f), level);
    }

    /// <summary>The sum of <paramref name="value"/> over the terrains, each weighed by its share.</summary>
    public float Sum(Func<TerrainType, float> value) => _shares.Sum(s => s.Value * value(s.Key));
}
