using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Which ground squares may lose their centre vertex in the visible mesh (ADR-849).</summary>
public sealed class GroundTriangulation(AdventureMap map, int level)
{
    private readonly bool[] _plain = new bool[map.Width * map.Height];

    public bool IsPlain(int x, int y) => _plain[(y * map.Width) + x];

    // Chunks own disjoint tiles. A road, river or terrain edit can change the
    // triangulation even if every height sample in that chunk stays the same.
    public bool Refresh(int left, int top, int chunkTiles)
    {
        var changed = false;
        var right = Math.Min(map.Width, left + chunkTiles);
        var bottom = Math.Min(map.Height, top + chunkTiles);
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                var tile = new MapPosition(x, y, level);
                var plain = map.GetTerrain(tile) is not (TerrainType.Rock or TerrainType.Water or TerrainType.ShallowWater)
                    && map.GetRiver(tile) == RiverType.None && map.GetRoad(tile) == RoadType.None;
                ref var previous = ref _plain[(y * map.Width) + x];
                changed |= previous != plain;
                previous = plain;
            }
        }

        return changed;
    }

    public readonly record struct Sample(Vector3 Position, Vector3 Normal, bool Coast = false);
    public enum Split { Fan, TopLeftToBottomRight, TopRightToBottomLeft }

    /// <summary>Clockwise corners a, b, d, c. Keep the four triangles near water, at cliffs or on steep faces.</summary>
    public static Split Choose(in Sample a, in Sample b, in Sample c, in Sample d, in Sample centre, float water)
    {
        const float minUp = 0.955f;
        if (!Eligible(a) || !Eligible(b) || !Eligible(c) || !Eligible(d) || !Eligible(centre)
            || !Gentle(a, b, centre) || !Gentle(b, d, centre) || !Gentle(d, c, centre) || !Gentle(c, a, centre))
        {
            return Split.Fan;
        }

        var ad = Cost(a, d, centre);
        var bc = Cost(b, c, centre);
        if (ad <= 1f && ad <= bc && Gentle(a, b, d) && Gentle(a, d, c)) return Split.TopLeftToBottomRight;
        if (bc <= 1f && Gentle(a, b, c) && Gentle(b, d, c)) return Split.TopRightToBottomLeft;
        return Split.Fan;

        bool Eligible(in Sample s) => s.Position.Y > water + 0.125f && s.Normal.Y >= minUp && !s.Coast;

        static bool Gentle(in Sample i, in Sample j, in Sample k)
        {
            var n = Vector3.Cross(j.Position - i.Position, k.Position - i.Position);
            return -n.Y >= minUp * n.Length();
        }

        // Both surfaces agree on all four edges. Within each original triangle
        // their difference is linear, so its maximum is at the centre.
        static float Cost(in Sample i, in Sample j, in Sample mid)
        {
            var dy = Math.Abs(((i.Position.Y + j.Position.Y) * 0.5f) - mid.Position.Y);
            var dn = (((i.Normal + j.Normal) * 0.5f) - mid.Normal).Length();
            return Math.Max(dy / 0.010f, dn / 0.075f);
        }
    }
}
