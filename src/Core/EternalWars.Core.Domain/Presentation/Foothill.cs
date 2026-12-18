using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One step of a ridge. The tall end backs into the obstacle, the broken end points out and downhill.</summary>
public readonly record struct Foothill(float Turn, float Height, float Across, float Depth, SceneryArtModel? Shrub)
{
    private static readonly (int X, int Y)[] Sides = [(0, 1), (1, 0), (0, -1), (-1, 0)];

    public static Foothill At(AdventureMap map, MapPosition origin, Footprint footprint, int dx, int dy, bool mountain)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(footprint);
        var tile = origin.Offset(dx, dy);
        var terrain = map.GetTerrain(tile);
        var high = map.GroundHeightAt(tile);
        var turn = SceneryDressing.Sample(origin, 41) * MathF.Tau;
        var best = float.NegativeInfinity;
        var open = 0;
        for (var i = 0; i < Sides.Length; i++)
        {
            var (x, y) = Sides[i];
            var col = dx + x;
            var row = dy + y;
            if (row >= 0 && row < footprint.Height && col >= 0 && col < footprint.Width && footprint.Rows[row][col] == 'B')
            {
                continue;
            }

            open++;
            // Sample only this blocked cell's corners. No hidden obstacles or nearby road data.
            var drop = high - map.GroundHeightAt(tile.Level, tile.X + x * 0.5f, tile.Y + y * 0.5f);
            var score = drop + (0.055f * SceneryDressing.Sample(tile, 42 + i));
            if (score > best)
            {
                best = score;
                turn = i * (MathF.PI / 2);
            }
        }

        // Let the middle carry the mass. Vary the strike slightly but keep the slope readable.
        turn += (SceneryDressing.Sample(tile, 46) - 0.5f) * 0.78f;
        var rise = open switch { 0 => 0.93f, 1 => 0.59f, 2 => 0.38f, _ => 0.26f };
        var height = rise * (0.78f + (0.44f * SceneryDressing.Sample(tile, 47)));
        if (!mountain)
        {
            height *= 0.67f;
        }

        var width = 0.91f + (0.26f * SceneryDressing.Sample(tile, 48));
        var depth = 0.95f + (0.17f * SceneryDressing.Sample(tile, 49));
        SceneryArtModel? shrub = null;
        if (mountain && open > 0 && best < 0.19f && SceneryDressing.Sample(tile, 50) < 0.24f)
        {
            var choices = SceneryArt.Default.Dressing(SceneryArt.Undergrowth, terrain);
            if (choices.Count > 0)
            {
                shrub = choices[(int)(SceneryDressing.Sample(tile, 51) * choices.Count)];
            }
        }

        return new Foothill(turn, height, width, depth, shrub);
    }
}
