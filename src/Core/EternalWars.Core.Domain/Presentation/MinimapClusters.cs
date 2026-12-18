using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One symbol at its leader's position, in minimap pixels. Count includes the leader.</summary>
public readonly record struct MinimapCluster(MinimapPictogram Leader, float X, float Y, float Side, bool Selected, int Count);

/// <summary>Pack the visible symbols at the size of the HUD, keeping their anchors stable as neighbours appear and disappear.</summary>
public static class MinimapClusters
{
    public static IReadOnlyList<MinimapCluster> Arrange(
        IReadOnlyList<MinimapPictogram> markers, IReadOnlyCollection<HeroId> selected, float cellPixels, float width, float height)
    {
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(selected);
        var shortest = Math.Min(width, height);
        if (markers.Count == 0 || shortest <= 0 || cellPixels <= 0)
        {
            return [];
        }

        var side = Math.Min(shortest, Math.Clamp(8f + (1.5f * cellPixels), 13.5f, 19f));
        var result = new List<MinimapCluster>();
        // A square bin of the smallest symbol's width can hold at most one centre. Zero means empty.
        var bins = new int[(int)(width / side) + 1, (int)(height / side) + 1];
        bool IsSelected(MinimapPictogram mark) => mark.Hero is { } hero && selected.Contains(hero);

        foreach (var mark in markers.OrderByDescending(m => IsSelected(m) ? 10 : Priority(m)))
        {
            var active = IsSelected(mark);
            var size = active ? Math.Min(shortest, side * 1.3f) : side;
            var half = size / 2;
            var x = Math.Clamp(((float)mark.X + 0.5f) * cellPixels, half, width - half);
            var y = Math.Clamp(((float)mark.Y + 0.5f) * cellPixels, half, height - half);
            var candidate = new MinimapCluster(mark, x, y, size, active, 1);
            var column = (int)(x / side);
            var row = (int)(y / side);
            var match = Overlap(result, bins, column, row, candidate);
            if (match >= 0)
            {
                var cluster = result[match];
                result[match] = cluster with { Count = cluster.Count + 1 };
            }
            else
            {
                result.Add(candidate);
                bins[column, row] = result.Count;
            }
        }

        return result;
    }

    // The selection ring can reach one bin beyond the eight neighbours. A mark bridging two groups goes to the nearer one.
    private static int Overlap(List<MinimapCluster> groups, int[,] bins, int column, int row, MinimapCluster mark)
    {
        var closest = -1;
        var distance = float.PositiveInfinity;
        for (var y = Math.Max(0, row - 2); y <= Math.Min(bins.GetUpperBound(1), row + 2); y++)
        {
            for (var x = Math.Max(0, column - 2); x <= Math.Min(bins.GetUpperBound(0), column + 2); x++)
            {
                var index = bins[x, y] - 1;
                if (index < 0)
                {
                    continue;
                }

                var other = groups[index];
                var dx = Math.Abs(mark.X - other.X);
                var dy = Math.Abs(mark.Y - other.Y);
                var squared = (dx * dx) + (dy * dy);
                if (Math.Max(dx, dy) < (mark.Side + other.Side) / 2 && squared < distance)
                {
                    closest = index;
                    distance = squared;
                }
            }
        }

        return closest;
    }

    private static int Priority(MinimapPictogram marker) => (marker.Remembered ? 0 : 5) + (marker.Kind switch
    {
        MinimapPictogramKind.Hero => 4,
        MinimapPictogramKind.Town => 3,
        MinimapPictogramKind.Guard => 2,
        MinimapPictogramKind.Portal or MinimapPictogramKind.Underground => 1,
        _ => 0,
    });
}
