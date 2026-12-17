using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Visual turns of resource models. A site keeps its turn when it changes state (ADR-608).</summary>
public static class ResourceModelLayout
{
    // At 15° these dimensions project to just under 3 by 2 tiles. Preserve height and the buried footing.
    public const float YardWidth = 2.74f;
    public const float YardDepth = 1.33f;

    public static float SiteDegrees(MapPosition position) => (TileHash(position) & 0x100) == 0 ? 15f : -15f;

    // Show the lit flank of the logs beside the cut ends in the morning sun (ADR-484).
    public static float PileDegrees(MapPosition position, bool lumber)
    {
        var degrees = 30f + (15f * (TileHash(position) % 1000) / 999f);
        return lumber ? -degrees : degrees;
    }

    private static uint TileHash(MapPosition position)
    {
        var hash = unchecked(((uint)position.X * 2654435761u) ^ ((uint)position.Y * 40503u) ^ ((uint)position.Level * 97u));
        return hash ^ (hash >> 15);
    }
}
