using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Ground probes two tiles apart (ADR-725). RGB stores diffuse return for unit incident light,
/// alpha the cosine-weighted fraction of sky blocked by nearby ground. One level and viewer at a time.</summary>
public sealed class TerrainIrradiance(AdventureMap map, Rgb[] reflectance)
{
    public const int Spacing = 2;
    private const int Reach = 2;
    private readonly record struct Sample(float Height, Rgb Colour);
    private readonly Sample[] _tiles = new Sample[map.Width * map.Height];
    public int Width { get; } = (map.Width + Spacing - 1) / Spacing;
    public int Height { get; } = (map.Height + Spacing - 1) / Spacing;
    public byte[] Rgba { get; } = new byte[4 * ((map.Width + Spacing - 1) / Spacing) * ((map.Height + Spacing - 1) / Spacing)];

    // The part of the overhead sun reaching horizontal ground, plus diffuse skylight.
    public static Rgb Incident(MapLighting light, float elevation) =>
        light.Sun.Times(light.SunEnergy * Math.Max(0f, MathF.Sin(elevation * MathF.PI / 180f)))
            .Plus(light.Sky.Times(0.24f * light.SkyEnergy));

    /// <summary>Pass the whole level on creation, handover or level change. Subsequent edits need
    /// only the affected tile corners. Neither moving objects nor unexplored tiles supply light.</summary>
    public void Update(int level, Func<MapPosition, bool> known, CornerArea changed)
    {
        if (changed.IsEmpty) return;
        var area = changed.Grow(1).Clip(map);
        for (var y = area.Top; y <= Math.Min(area.Bottom, map.Height - 1); y++)
        for (var x = area.Left; x <= Math.Min(area.Right, map.Width - 1); x++)
        {
            var tile = new MapPosition(x, y, level);
            _tiles[y * map.Width + x] = known(tile)
                ? new(map.GroundHeightAt(tile), reflectance[(int)map.GetTerrain(tile)])
                : new(float.NaN, default);
        }

        var probes = area.Grow(Reach).Clip(map);
        for (var j = probes.Top / Spacing; j <= Math.Min(probes.Bottom / Spacing, Height - 1); j++)
        for (var i = probes.Left / Spacing; i <= Math.Min(probes.Right / Spacing, Width - 1); i++)
            Gather(i * Spacing, j * Spacing, 4 * (j * Width + i));
    }

    private void Gather(int x, int y, int offset)
    {
        var centre = _tiles[y * map.Width + x];
        if (float.IsNaN(centre.Height))
        {
            Array.Clear(Rgba, offset, 4);
            return;
        }

        var colour = centre.Colour.Times(3f);
        var weight = 3f;
        var blocked = 0f;
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            var horizon = 0f;
            for (var step = 1; step <= Reach; step++)
            {
                var tx = x + step * dx;
                var ty = y + step * dy;
                if (tx < 0 || tx >= map.Width || ty < 0 || ty >= map.Height) break;
                var sample = _tiles[ty * map.Width + tx];
                if (float.IsNaN(sample.Height)) break;
                var distance2 = step * step * (dx * dx + dy * dy);
                var rise = Math.Max(0f, sample.Height - centre.Height);
                // sin² of elevation integrates the missing sky cosine over this azimuth.
                var cover = rise * rise / (distance2 + rise * rise);
                var contribution = (1f - horizon) / distance2;
                colour = colour.Plus(sample.Colour.Times(contribution));
                weight += contribution;
                horizon = Math.Max(horizon, cover);
            }
            blocked += horizon;
        }

        Rgba[offset] = Channel(colour.R / weight);
        Rgba[offset + 1] = Channel(colour.G / weight);
        Rgba[offset + 2] = Channel(colour.B / weight);
        Rgba[offset + 3] = Channel(blocked / 8f);
    }

    private static byte Channel(float value) => (byte)MathF.Round(Math.Clamp(value, 0f, 1f) * 255f);
}
