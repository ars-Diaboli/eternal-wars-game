using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Local relief and path connections on the chart. Even a diagonal link only sees explored cells.</summary>
public sealed class MinimapSurvey
{
    private readonly IReadOnlyList<MinimapCell> _cells;
    private readonly int _width;
    private readonly int _height;
    private readonly Func<int, int, bool> _road;
    private readonly Func<int, int, bool> _river;

    public MinimapSurvey(IReadOnlyList<MinimapCell> cells, int width)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _cells = cells;
        _width = width;
        _height = cells.Count / width;
        _road = (x, y) => At(x, y) is { Explored: true, Road: not RoadType.None };
        _river = (x, y) => At(x, y) is { Explored: true, River: not RiverType.None };
    }

    public int Roads(int x, int y) => PathLinks.Of(_road, x, y);

    public int Rivers(int x, int y) => PathLinks.Of(_river, x, y);

    /// <summary>Light from the upper left. Continue the local height across the edge of knowledge to keep it flat.</summary>
    public float Shade(int x, int y)
    {
        var cell = At(x, y);
        if (!cell.Explored)
        {
            return 1f;
        }

        float Height(int dx, int dy) => At(x + dx, y + dy) is { Explored: true } neighbour ? neighbour.Height : cell.Height;
        var slope = Height(1, 0) - Height(-1, 0) + Height(0, 1) - Height(0, -1);
        return 1f + Math.Clamp((0.16f * slope) + (0.025f * cell.Height), -0.24f, 0.24f);
    }

    private MinimapCell At(int x, int y) =>
        x >= 0 && x < _width && y >= 0 && y < _height ? _cells[(y * _width) + x] : default;
}
