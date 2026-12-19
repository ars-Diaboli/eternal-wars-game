namespace EternalWars.Core.Domain.Presentation;

/// <summary>Stable thinning of decorative patches. A rank belongs to the root, independent of who can see it.</summary>
public static class CoverDensity
{
    /// <summary>Upper bound on a grass blade's remaining extent after the shader flattens it at 17–25 m.</summary>
    public static float GrassExtent(float heightAboveHighestRoot)
    {
        var t = Math.Clamp((heightAboveHighestRoot - 17f) / 8f, 0f, 1f);
        return 1f - (t * t * (3f - (2f * t)));
    }

    /// <summary>Minimum render pixels per world unit at which this patch is retained.</summary>
    public static float Threshold(float x, float z, int level, int model, float side)
    {
        // Include sub-tile position so neighbours from a single colony disappear separately.
        var hash = unchecked((uint)(((int)(x * 1024) * 73856093) ^ ((int)(z * 1024) * 19349663)
            ^ (level * 83492791) ^ (model * 1610612741)));
        hash ^= hash >> 16;
        hash *= 0x7feb352d;
        hash ^= hash >> 15;
        hash *= 0x846ca68b;
        hash ^= hash >> 16;
        var rank = (hash >> 8) * (1f / 16777216f);
        // All visible from 16 px. At half that size a little over half remain.
        return (3f + (13f * rank * rank)) / side;
    }

    /// <summary>Count a sorted prefix, including roots exactly at their threshold.</summary>
    public static int Visible(ReadOnlySpan<float> thresholds, float pixelsPerUnit)
    {
        var low = 0;
        var high = thresholds.Length;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (thresholds[middle] <= pixelsPerUnit)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }
}
