using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Lowest possible visible receiver on explored, opaque ground in a running game (ADR-716).</summary>
public sealed class ShadowReceivers(AdventureMap map, float tileSize, float levelSpacing)
{
    // Unknown or wet ground cannot shorten a sweep. A running game's terrain is immutable.
    private const sbyte Unknown = sbyte.MinValue;
    private readonly sbyte[] _minimum = new sbyte[map.Width * map.Height * map.Levels];
    private bool _ready;

    public void SetViewer(FogOfWar fog, PlayerId viewer)
    {
        Array.Fill(_minimum, Unknown);
        foreach (var tile in fog.ExploredOf(viewer)) Observe(tile);
        _ready = true;
    }

    public void Reveal(IReadOnlyList<MapPosition> positions)
    {
        for (var i = 0; i < positions.Count; i++) Observe(positions[i]);
    }

    private void Observe(MapPosition tile)
    {
        if (map.GetTerrain(tile) is TerrainType.Water or TerrainType.ShallowWater) return;
        var stride = map.Width + 1;
        var i = (tile.Y * stride) + tile.X;
        var row = map.Corners(tile.Level);
        _minimum[Index(tile.X, tile.Y, tile.Level)] = Math.Min(Math.Min(row[i], row[i + 1]),
            Math.Min(row[i + stride], row[i + stride + 1]));
    }

    private int Index(int x, int z, int level) => (((level * map.Height) + z) * map.Width) + x;

    // A ray to a point below the opaque terrain must cross the surface first. Require
    // the camera safely above the highest possible ground and inside the map as well.
    internal bool Covers(int level, Vector3 eye)
    {
        const float ceiling = ((float)ReliefLimits.StoredMax / ReliefLimits.StepsPerCell)
            + ReliefSurface.MostLift + LandscapeSurface.Amplitude;
        return _ready && (uint)level < (uint)map.Levels && tileSize > 0 &&
            eye.Y + (level * levelSpacing) > (ceiling + 0.5f) * tileSize &&
            eye.X >= 0 && eye.X <= (map.Width - 1) * tileSize &&
            eye.Z >= 0 && eye.Z <= (map.Height - 1) * tileSize;
    }

    /// <summary>Return true only when every possible point of the shadow is buried.</summary>
    internal bool BelowGround(int level, Vector3 first, Vector3 last, Vector3 halfSize)
    {
        // ReliefSurface is monotone between corners. Include the two-corner smoothing
        // stencil and every tile touching it. This also excludes beaches and cliff coasts.
        const int border = ShownRelief.Radius + 1;
        var lo = (Vector3.Min(first, last) - halfSize) / tileSize;
        var hi = (Vector3.Max(first, last) + halfSize) / tileSize;
        var left = (int)MathF.Floor(lo.X + 0.5f) - border;
        var top = (int)MathF.Floor(lo.Z + 0.5f) - border;
        var right = (int)MathF.Floor(hi.X + 0.5f) + border;
        var bottom = (int)MathF.Floor(hi.Z + 0.5f) + border;
        if (left < 0 || top < 0 || right >= map.Width || bottom >= map.Height) return false;

        var lowest = sbyte.MaxValue;
        for (var z = top; z <= bottom; z++)
        {
            var start = Index(left, z, level);
            for (var i = start; i <= start + right - left; i++)
            {
                lowest = Math.Min(lowest, _minimum[i]);
                if (lowest == Unknown) return false;
            }
        }

        // Allow the full landscape roll, the deeper of the road and river cuts (0.15)
        // and another 5 cm for rounding. Everything above the ground can still receive.
        var minimum = (ShownRelief.MinimumWithRock(lowest) / ReliefLimits.StepsPerCell) - LandscapeSurface.Amplitude - 0.2f;
        return first.Y + halfSize.Y < (minimum * tileSize) - (level * levelSpacing);
    }
}
